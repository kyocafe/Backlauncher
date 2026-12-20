using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BacklauncherApp {
public partial class MainWindow {
 public static int FinalRegression(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;int count=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
  try{
   var library=new Library();for(int i=0;i<100;i++)library.Entries.Add(new Entry{Title="Entry "+i.ToString("D4")});var main=new MainWindow(library);main.Show();main.UpdateLayout();var first=main.cards.Children[0];foreach(string text in new[]{"Entry 0","Entry 00","Entry 009"})main.search.Text=text;check(ReferenceEquals(first,main.cards.Children[0]),"typing coalesces refreshes instead of rebuilding each keystroke");ReviewTests.Pump(400);check(main.count.Text=="10 of 100 entries","debounced search applies the last query");main.search.Text="Entry 0099";main.SetView("List");check(main.ListCount==1,"view change flushes current search immediately");main.search.Text="";check(main.ListCount==100,"clearing search restores results immediately");main.search.Text="pending";main.Close();check(!main.searchTimer.IsEnabled,"closing stops pending search refresh");ReviewTests.Pump(250);
   string cover=CoverFiles.SaveImage(Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///ywAAAAAAQABAAACAUwAOw=="));foreach(var entry in library.Entries)entry.Cover=cover;
   DeferredCoverImage.loaders.Wait();DeferredCoverImage.loaders.Wait();MainWindow list=null;
   try{OptionsStore.Save(new ViewSettings{ViewMode="List"});list=new MainWindow(library);list.Show();list.UpdateLayout();ReviewTests.Pump(50);var waiting=ReviewTests.All<DeferredCoverImage>(list).ToList();check(waiting.Count>0&&waiting.All(i=>i.Source==null),"List remains responsive while image workers are occupied");}finally{DeferredCoverImage.loaders.Release(2);}
   ReviewTests.Pump(500);var shown=ReviewTests.All<DeferredCoverImage>(list).ToList();check(shown.Any(i=>i.Source!=null&&i.Source.IsFrozen),"List receives frozen decoded images asynchronously");var scroll=FindScroll(list.table);scroll.ScrollToEnd();list.UpdateLayout();ReviewTests.Pump(350);check(shown.All(i=>i.Source==null),"scrolling List releases offscreen images");list.SetView("Covers");list.UpdateLayout();check(shown.All(i=>i.Source==null),"switching away from List releases its images");list.Close();ReviewTests.Pump(150);
   var shared=new Library();for(int i=0;i<25;i++)shared.Entries.Add(new Entry{Title="Shared "+i,Cover=cover,CoverZoom=1+i*.02});string zip=Path.Combine(root,"shared.zip");LibraryArchive.Export(zip,shared);var imported=LibraryArchive.Import(zip,new Library(),true);check(imported.Entries.Count==25&&imported.Entries.Select(e=>e.Cover).Distinct().Count()==1,"archive imports a shared cover only once");check(imported.Entries[24].CoverZoom==shared.Entries[24].CoverZoom,"shared image preserves independent framing");
   shared.Entries.Add(new Entry{Title="Bad",Media="Invalid"});LibraryArchive.Export(zip,shared);int before=Directory.GetFiles(Store.CoversRoot).Length;string xml=File.ReadAllText(Store.FileName);bool rejected=false;try{LibraryArchive.Import(zip,new Library(),true);}catch(IOException){rejected=true;}check(rejected&&Directory.GetFiles(Store.CoversRoot).Length==before&&File.ReadAllText(Store.FileName)==xml,"failed import rolls back shared cover and preserves library");
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(BitmapSource.Create(64,4096,96,96,PixelFormats.Bgra32,null,new byte[64*4096*4],256)));string portrait=Path.Combine(root,"tall.png");using(var stream=File.Create(portrait))png.Save(stream);var asset=BackgroundFiles.Import(root,portrait);check(asset.Image.PixelHeight==2560&&asset.Image.PixelWidth<=40,"portrait background caps its longest edge");check(BackgroundFiles.Load(root,asset.File).PixelHeight==2560&&File.Exists(portrait),"reopening remains bounded and keeps original");
   var owner=new MainWindow(new Library());owner.Show();var weak=ClosedAuditDialogs(owner);ReviewTests.Pump(200);GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();ReviewTests.Pump(100);check(weak.All(w=>!w.IsAlive),"closed Options, entry search and Steam dialogs are collectible");owner.Close();
   File.WriteAllText(Path.Combine(root,"final-regression-results.txt"),"PASS: "+count+" responsiveness, image lifetime, archive rollback and memory checks");return 0;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"final-regression-results.txt"),ex.ToString());return 1;}
 }
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static List<WeakReference> ClosedAuditDialogs(MainWindow owner){var weak=new List<WeakReference>();for(int i=0;i<5;i++){var options=new AboutWindow{Owner=owner};options.Show();options.UpdateLayout();options.Close();weak.Add(new WeakReference(options));var search=new CoverPicker("","",false,true){Owner=owner};search.Show();search.Close();weak.Add(new WeakReference(search));var steam=new SteamSearchWindow("",false){Owner=owner};steam.Show();steam.Close();weak.Add(new WeakReference(steam));}return weak;}
}
}
