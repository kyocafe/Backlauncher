using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BacklauncherApp {
public static class OptimizationTests {
 static T Find<T>(DependencyObject root) where T:DependencyObject{var result=root as T;if(result!=null)return result;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){result=Find<T>(VisualTreeHelper.GetChild(root,i));if(result!=null)return result;}return null;}
 static bool ChooseCover(Editor editor,string path,bool accept){
  bool seen=false;var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
  timer.Tick+=(s,e)=>{var dialog=Application.Current.Windows.OfType<CoverFramingWindow>().FirstOrDefault();if(dialog==null)return;seen=true;Find<Slider>(dialog).Value=2;timer.Stop();dialog.DialogResult=accept;};
  timer.Start();try{editor.ChooseCover(path,false);}finally{timer.Stop();}return seen;
 }
 static void PumpUntil(Func<bool> condition){
  var frame=new DispatcherFrame();var deadline=DateTime.UtcNow.AddSeconds(5);
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(10)};
  timer.Tick+=(s,e)=>{if(condition()||DateTime.UtcNow>=deadline)frame.Continue=false;};
  timer.Start();try{Dispatcher.PushFrame(frame);}finally{timer.Stop();}
  if(!condition())throw new Exception("Timed out waiting for background work.");
 }
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static WeakReference CacheTestImage(string path,int size){return new WeakReference(CoverFraming.Load(path,size));}
 public static int Run(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;
  int checks=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);checks++;};
  TcpListener listener=null;
  try{
   string path=Path.Combine(root,"cache.png");
   var row=new EntryRow(new Entry{Cover=path},()=>{},()=>{});
   var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(2,3,96,96,PixelFormats.Bgra32,null,new byte[24],8)));
   using(var file=File.Create(path))encoder.Save(file);
   check(row.Cover!=null,"list defers cover decoding until requested");
   var first=CoverFraming.Load(path,520);
   check(ReferenceEquals(first,CoverFraming.Load(path,520)),"decoded image reused across refreshes");
   using(var exclusive=File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None))check(exclusive.Length>0,"decoded image releases file handle");
   File.SetLastWriteTimeUtc(path,DateTime.UtcNow.AddMinutes(1));
   check(!ReferenceEquals(first,CoverFraming.Load(path,520)),"modified cover invalidates cached pixels");
   var liveImage=CoverFraming.Load(path,520);
   var discarded=new[]{CacheTestImage(path,32),CacheTestImage(path,48),CacheTestImage(path,64)};
   GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
   check(discarded.All(image=>!image.IsAlive),"diagnostic collection frees the unreferenced cover bitmaps");
   int beforeSweep=CoverFraming.CachedImageCount;
   bool reused=true;
   for(int hit=0;hit<16;hit++)reused&=ReferenceEquals(liveImage,CoverFraming.Load(path,520));
   check(reused&&CoverFraming.CachedImageCount<=beforeSweep-discarded.Length,"cache hits prune dead references below capacity while retaining live pixels");
   for(int size=1;size<=140;size++)CoverFraming.Load(path,size);
   check(CoverFraming.CachedImageCount<=128,"weak image cache metadata is bounded");
   var library=new Library();library.Entries.Add(new Entry{Title="Example",Media="Game"});
   OptionsStore.Save(new ViewSettings{RetroArchPath="remembered.exe",RetroLastCore="remembered.dll"});
   var window=new MainWindow(library);window.Show();
   using(var locked=File.Open(OptionsStore.FileName,FileMode.Open,FileAccess.Read,FileShare.None)){
    var settings=window.CurrentSettings();check(settings.RetroArchPath=="remembered.exe"&&settings.RetroLastCore=="remembered.dll","settings snapshot does not reread disk");
   }
   window.SetFilters("",Logic.Media,Logic.States);window.Close();
   check(OptionsStore.Load().RetroArchPath=="remembered.exe","saving preferences preserves launcher defaults");
   check(GameCovers.Normalize("  PókÉmon---[Red]  ")=="pokemon red","normalization preserves accent punctuation behavior");
   check(GameCovers.Normalize("a\u0301  b\t c")=="a b c","normalization handles combining marks and whitespace");
   var index=new ThumbnailIndex();index.Platforms["Test"]=Enumerable.Range(0,10000).Select(i=>"World game "+i.ToString("D5")+" (USA).png").Reverse().ToList();
   var found=GameCovers.Match(index,"world");
   check(found.Count==24&&found[0].Title=="World game 00000 (USA)"&&found[23].Title=="World game 00023 (USA)","large search retains best 24 candidates");
   index.Platforms["Test"].Add("World.png");index.Platforms["Test"].Add("World.png");
   found=GameCovers.Match(index,"world");check(found[0].Title=="World"&&found.Select(r=>r.Url).Distinct().Count()==24,"exact matches rank first and duplicates removed");
   using(var canceled=new CancellationTokenSource()){
    canceled.Cancel();bool stopped=false;try{GameCovers.Match(index,"world",canceled.Token);}catch(OperationCanceledException){stopped=true;}
    check(stopped,"large local search honors cancellation");
   }
   listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var server=listener;int requests=0;
   var thread=new Thread(()=>{try{while(true){var socket=server.AcceptTcpClient();Interlocked.Increment(ref requests);ThreadPool.QueueUserWorkItem(state=>{using(var client=(TcpClient)state){try{client.ReceiveTimeout=1000;using(var stream=client.GetStream()){new StreamReader(stream).ReadLine();Thread.Sleep(500);}}catch{}}},socket);}}catch(SocketException){}catch(ObjectDisposedException){}}){IsBackground=true};thread.Start();
   string url="http://127.0.0.1:"+((IPEndPoint)listener.LocalEndpoint).Port+"/";
   var picker=new CoverPicker("Test","Game",false);picker.Show();
   picker.Populate(Enumerable.Range(0,30).Select(i=>new CoverResult{Title="Cover "+i,Url=url+i,Thumbnail=url+i}).ToList(),true);
   var pending=picker.PendingThumbnails;PumpUntil(()=>Volatile.Read(ref requests)==3);
   picker.Populate(new List<CoverResult>(),false);PumpUntil(()=>pending.IsCompleted);
   check(requests==3&&!pending.IsFaulted,"replacing results cancels queued thumbnail downloads");
   picker.Close();
   bool opened=false;var editor=new Editor(new Entry{Title="Automatic framing"});editor.Loaded+=(s,e)=>{opened=ChooseCover(editor,path,true);editor.Save();};
   check(editor.ShowDialog()==true&&opened,"selecting cover automatically opens framing");
   check(editor.Result.Cover==path&&editor.Result.CoverZoom==2,"automatic framing saves selected zoom");
   var cancelFraming=new Editor(new Entry{Title="Keep selected image"});cancelFraming.Loaded+=(s,e)=>{opened=ChooseCover(cancelFraming,path,false);cancelFraming.Save();};
   check(cancelFraming.ShowDialog()==true&&opened&&cancelFraming.Result.CoverZoom==1&&cancelFraming.Result.Cover==path,"cancel framing keeps newly chosen cover with default fit");
   check(File.Exists(path),"automatic framing preserves original file");
   var filter=new MultiFilter("MEDIA","All media",new[]{"Anime","Game","Book"});filter.SetSelection(new[]{"Game"});
   var boxes=filter.MenuControl.Items.OfType<MenuItem>().Select(item=>item.Header).OfType<CheckBox>().ToList();
   check(boxes.Single(box=>box.IsChecked==true).Content.Equals("Game"),"deferred filter menu restores selection before first opening");
   boxes.Single(box=>box.Content.Equals("Book")).IsChecked=true;
   check(filter.Selected.SequenceEqual(new[]{"Game","Book"}),"deferred filter checkboxes update selection");
   filter.SetSelection(new[]{"Anime"});check(boxes.Single(box=>box.IsChecked==true).Content.Equals("Anime"),"programmatic filters update an existing menu");
   var photo=new DeferredCoverImage(new Entry{Cover=path},216,300,()=>{});var photoWindow=new Window{Content=photo,Width=250,Height=350};photoWindow.Show();
   PumpUntil(()=>photo.Source!=null);check(photo.Source.IsFrozen,"background cover decoding returns frozen pixels to the UI");photoWindow.Close();
   bool missing=false;var broken=new DeferredCoverImage(new Entry{Cover=path+"missing"},216,300,()=>missing=true);var brokenWindow=new Window{Content=broken,Width=250,Height=350};brokenWindow.Show();
   PumpUntil(()=>missing);check(broken.Source==null,"missing background covers show a fallback without failing startup");brokenWindow.Close();
   MainWindow.CheckViewUpdates(check);
   string savedCover=CoverFiles.SaveImage(File.ReadAllBytes(path));
   var savedImage=CoverFraming.Load(savedCover,64);
   check(File.Exists(savedCover)&&savedImage!=null&&!Directory.GetFiles(Store.CoversRoot,"*.tmp").Any(),"normalized cover is readable and leaves no temporary file");
   var originalPng=File.ReadAllBytes(savedCover);
   bool blocked=false;try{CoverFiles.WritePng(savedCover,savedImage);}catch(IOException){blocked=true;}
   check(blocked&&File.ReadAllBytes(savedCover).SequenceEqual(originalPng)&&!File.Exists(savedCover+".tmp"),"rename failure preserves the existing cover and removes this attempt's temporary file");
   string other=Path.Combine(Store.CoversRoot,"reserved.png");
   File.WriteAllText(other+".tmp","Reserved");
   blocked=false;try{CoverFiles.WritePng(other,savedImage);}catch(IOException){blocked=true;}
   check(blocked&&File.ReadAllText(other+".tmp")=="Reserved"&&!File.Exists(other),"a failed temporary-file reservation preserves the existing file");
   File.Delete(other+".tmp");
   string firstExe=Path.Combine(root,"retro-first","retroarch.exe"),secondExe=Path.Combine(root,"retro-second","retroarch.exe");
   string firstCore=Path.Combine(Path.GetDirectoryName(firstExe),"cores","first_libretro.dll"),secondCore=Path.Combine(Path.GetDirectoryName(secondExe),"cores","second_libretro.dll");
   Directory.CreateDirectory(Path.GetDirectoryName(firstCore));Directory.CreateDirectory(Path.GetDirectoryName(secondCore));
   File.WriteAllText(firstCore,"");File.WriteAllText(secondCore,"");
   string manualCore=Path.Combine(root,"manual.dll");
   var coreEditor=new Editor(new Entry{Title="Choose a core"});coreEditor.Show();coreEditor.UpdateLayout();
   coreEditor.SetRetroArch(firstExe,manualCore,"");
   var pickerBox=ReviewTests.All<ComboBox>(coreEditor).Single(box=>box.Items.Contains(manualCore));
   check(!pickerBox.Items.Contains(firstCore),"typing queues discovery instead of enumerating cores synchronously");
   coreEditor.SetRetroArch(secondExe,manualCore,"");
   PumpUntil(()=>pickerBox.Items.Contains(secondCore));
   check(!pickerBox.Items.Contains(firstCore)&&Equals(pickerBox.SelectedItem,manualCore),"only the current path contributes discovered cores and the manual selection survives");
   coreEditor.SetRetroArch(firstExe,manualCore,"");
   coreEditor.Close();
   ReviewTests.Pump(230);
   check(!pickerBox.Items.Contains(firstCore),"closing the editor stops queued core discovery");
   File.WriteAllText(Path.Combine(root,"optimization-results.txt"),"PASS: "+checks+" optimization checks");return 0;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"optimization-results.txt"),ex.ToString());return 1;}
  finally{if(listener!=null)listener.Stop();}
 }
}
public partial class MainWindow {
 internal static void CheckViewUpdates(Action<bool,string> check){
  var alpha=new Entry{Title="Alpha",Media="Anime",Status="In progress",Progress=1,Total=8};
  var beta=new Entry{Title="Beta",Media="Anime",Status="In progress",Progress=2,Total=8};
  var book=new Entry{Title="Book",Media="Book",Status="Completed",Progress=3,Total=3};
  var library=new Library();library.Entries.AddRange(new[]{alpha,beta,book});
  var main=new MainWindow(library,true);main.Show();main.UpdateLayout();
  try{
   var card=main.coverCards[alpha];
   var play=ReviewTests.All<Button>(card).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Open Alpha");
   var edit=ReviewTests.All<Button>(card).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Edit Alpha");
   check(card.Focus()&&((Border)((StackPanel)play.Parent).Parent).Opacity==1,"keyboard focus reveals card actions");
   check(card.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next))&&play.IsKeyboardFocused,"Tab reaches Open on the focused card");
   check(play.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next))&&edit.IsKeyboardFocused,"Tab reaches Edit after Open");
   main.SetFilters("Alpha",Logic.Media,Logic.States);
   check(ReferenceEquals(card,main.cards.Children[0])&&main.coverCards.Count==1,"filtering retains matching cards and releases hidden cards");
   main.ResetFilters();main.SetSort("Title");main.SortColumn("TITLE");
   check(ReferenceEquals(card,main.cards.Children[2]),"reversing sort repositions existing cards");
   main.SetGroup("Media");
   check(ReferenceEquals(card,CoverGroupPanel((Border)main.groupedCards.Children[0]).Children[1]),"grouping reparents existing cards");
   main.AdjustProgress(alpha,1);
   check(ReferenceEquals(card,main.coverCards[alpha])&&card.ProgressNumber.Text=="2 / 8","updating progress changes the existing card");
   main.SetSort("Progress");
   main.AdjustProgress(beta,1);
   check(ReferenceEquals(card,CoverGroupPanel((Border)main.groupedCards.Children[0]).Children[1]),"progress sort reorders within the existing cover group");
   main.SetView("List");main.UpdateLayout();
   var header=ReviewTests.All<GridViewColumnHeader>(main.table).First(h=>h.Role==GridViewColumnHeaderRole.Normal&&Equals(h.Content,"PROGRESS"));
   var peer=System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(header);
   check(peer.GetName()=="Progress, sorted descending","column automation name describes descending order");
   main.SortColumn("PROGRESS");main.UpdateLayout();
   check(peer.GetName()=="Progress, sorted ascending","column automation name follows reversing the sort");
   main.SetSort("Title");main.UpdateLayout();
   check(peer.GetName()=="Progress","inactive column automation name omits sorting");
   var row=main.RowFor(alpha.Id);
   main.AdjustProgress(alpha,1);
   check(ReferenceEquals(row,main.RowFor(alpha.Id))&&row.CounterText=="3 / 8","updating progress keeps the existing List row");
   main.SetSort("Progress");main.UpdateLayout();
   row=main.RowFor(beta.Id);main.AdjustProgress(beta,1);
   var group=CollectionViewSource.GetDefaultView(main.table.ItemsSource).Groups.Cast<CollectionViewGroup>().First();
   check(ReferenceEquals(row,group.Items[0])&&!row.HasPrevious&&((EntryRow)group.Items[1]).HasPrevious,"progress sort moves the existing grouped List row and updates its separators");
  }finally{main.Close();}
   var settings=OptionsStore.Load();settings.ViewMode="List";settings.Columns=new List<ColumnSetting>{new ColumnSetting{Header="TITLE",Width=245}};OptionsStore.Save(settings);
   var changedLibrary=new Library();
   var live=new MainWindow(changedLibrary);live.Show();
   var ordinary=new Editor(new Entry{Title="Ordinary edit",Media="Book"},true,true,live);
   ordinary.Loaded+=(s,e)=>ordinary.Save();
   check(ordinary.ShowDialog()==true,"ordinary entry is ready to commit");
   ReviewTests.Pump(750);
   File.SetLastWriteTimeUtc(OptionsStore.FileName,DateTime.UtcNow.AddHours(-1));
   DateTime preferencesStamp=File.GetLastWriteTimeUtc(OptionsStore.FileName);
   using(var locked=File.Open(OptionsStore.FileName,FileMode.Open,FileAccess.Read,FileShare.None))
    check(live.CommitEditor(ordinary,null),"ordinary entry commits while the preferences file is locked");
   check(live.CurrentSettings().RetroArchPath=="remembered.exe"&&live.CurrentSettings().RetroLastCore=="remembered.dll","ordinary commit keeps the RetroArch defaults in memory");
   ReviewTests.Pump(750);
   check(File.GetLastWriteTimeUtc(OptionsStore.FileName)==preferencesStamp&&live.IsListVisible,"ordinary commit restores List columns without scheduling a preferences rewrite");
   live.search.Text="Ordinary";
   live.Refresh(false);
   ReviewTests.Pump(750);
   check(OptionsStore.Load().Search=="Ordinary","an entry refresh preserves a pending search preference");
   live.Close();
 }
}
}
