using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace BacklauncherApp {
public static class ReviewTests {
 internal static System.Collections.Generic.IEnumerable<T> All<T>(DependencyObject root) where T:DependencyObject{if(root==null)yield break;var value=root as T;if(value!=null)yield return value;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var child in All<T>(VisualTreeHelper.GetChild(root,i)))yield return child;}
 internal static void Pump(int milliseconds){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(milliseconds)};timer.Tick+=(s,e)=>frame.Continue=false;timer.Start();try{Dispatcher.PushFrame(frame);}finally{timer.Stop();}}
 public static int Run(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;
  AppDomain.CurrentDomain.UnhandledException+=(s,e)=>File.WriteAllText(Path.Combine(root,"fatal.txt"),e.ExceptionObject.ToString());
  Application.Current.DispatcherUnhandledException+=(s,e)=>File.WriteAllText(Path.Combine(root,"unhandled.txt"),e.Exception.ToString());
  int checks=0;var failures=new System.Collections.Generic.List<string>();Action<bool,string> check=(ok,name)=>{checks++;if(!ok)failures.Add(name);};
  try{
   OptionsStore.Save(new ViewSettings{RetroArchPath="retroarch.exe"});var options=OptionsStore.Load();
   check(options.Media==null&&options.States==null,"partial preferences must not turn default filters into empty selections");
   OptionsStore.Save(new ViewSettings{Media=new System.Collections.Generic.List<string>(),States=new System.Collections.Generic.List<string>()});options=OptionsStore.Load();
   check(options.Media!=null&&options.Media.Count==0&&options.States!=null&&options.States.Count==0,"explicit None filters stay empty");
   check(ReferenceEquals(UI.Brush("#246956"),UI.Brush("#246956"))&&System.Windows.Data.BindingOperations.IsDataBound(UI.Brush("#246956"),SolidColorBrush.ColorProperty),"theme colors share a brush bound to the editable palette");
   check(ReferenceEquals(UI.Brush("#123456"),UI.Brush("#123456"))&&UI.Brush("#123456").IsFrozen,"non-theme colors still share immutable brushes");
   string path=CoverFiles.SaveImage(Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///ywAAAAAAQABAAACAUwAOw=="));
   var row=new EntryRow(new Entry{Cover=path},()=>{},()=>{});var weak=ReadCover(row);
   GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();check(!weak.IsAlive,"a retained list row must not retain decoded pixels when no image control uses them");check(row.Cover!=null,"list cover reloads after collection");GC.KeepAlive(row);
   OptionsStore.Save(new ViewSettings{Media=Logic.Media.ToList(),States=Logic.States.ToList()});
   var data=new Library();for(int i=0;i<100;i++)data.Entries.Add(new Entry{Title="Entry "+i.ToString("D3"),Cover=path,Media=i<50?"Anime":"Book"});
   var window=new MainWindow(data);window.Show();window.UpdateLayout();Pump(1000);
   var images=All<DeferredCoverImage>(window).ToList();check(images.Count==100&&images.Count(i=>i.Source!=null)>0&&images.Count(i=>i.Source!=null)<40,"gallery decodes only visible covers and a small lookahead");
   var scroll=All<ScrollViewer>(window).First(v=>All<DeferredCoverImage>(v).Any());scroll.ScrollToEnd();window.UpdateLayout();Pump(700);
   check(images[0].Source==null&&images.Last().Source!=null,"scrolling releases old cover pixels and loads the destination (first="+(images[0].Source!=null)+", last="+(images.Last().Source!=null)+", offset="+scroll.VerticalOffset+", max="+scroll.ScrollableHeight+")");
   scroll.ScrollToTop();window.UpdateLayout();Pump(500);check(images[0].Source!=null&&images.Last().Source==null,"scrolling back restores covers");
   window.SetGroup("Media");window.SetEntrySize(.5);window.UpdateLayout();Pump(500);images=All<DeferredCoverImage>(window).ToList();check(images.Any(i=>i.Source!=null)&&images.Count(i=>i.Source!=null)<100,"grouped and resized cover views retain viewport loading");
   window.SetView("List");window.UpdateLayout();Pump(200);check(images.All(i=>i.Source==null),"switching view releases gallery images");window.SetView("Covers");window.UpdateLayout();Pump(500);check(All<DeferredCoverImage>(window).Any(i=>i.Source!=null),"switching back reloads gallery images");window.Close();
   File.WriteAllText(Path.Combine(root,"review-results.txt"),(failures.Count==0?"PASS: "+checks+" checks":"FAIL: "+string.Join("; ",failures)));return failures.Count==0?0:1;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"review-results.txt"),ex.ToString());return 1;}
 }
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static WeakReference ReadCover(EntryRow row){return new WeakReference(row.Cover);}
}
}
