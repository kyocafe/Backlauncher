using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Xml.Linq;
using System.Xml.Serialization;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Threading;
using System.Threading.Tasks;

namespace BacklauncherApp {
public static class MediaOptionsTests {
 static System.Collections.Generic.IEnumerable<T> All<T>(DependencyObject root) where T:DependencyObject{if(root==null)yield break;var match=root as T;if(match!=null)yield return match;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var item in All<T>(VisualTreeHelper.GetChild(root,i)))yield return item;}
 static bool IsLastDate(TextBlock text){return text.IsVisible&&(text.Text=="Never opened"||text.Text.StartsWith("Opened ")||text.Text.StartsWith("Last opened:"));}
 public static int Run(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;int count=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
  try{
   var movie=new Entry{Title="Movie",Media="Movie",Progress=99,Total=1,Start=new DateTime(2026,2,1),End=new DateTime(2026,1,1),Score=8.5,LastOpened=new DateTime(2026,1,2)};
   check(!Logic.HasProgress(movie.Media)&&Logic.Validate(movie)==null&&new EntryRow(movie,()=>{},()=>{}).Start=="","movies ignore hidden unused progress and start date");
   var movieEditor=new Editor(movie,false);movieEditor.Show();movieEditor.UpdateLayout();
   check(!movieEditor.ProgressVisible&&!All<TextBlock>(movieEditor).Any(t=>t.IsVisible&&t.Text=="Start date"),"movie editor hides progress and start date");
   check(All<TextBlock>(movieEditor).Any(t=>t.IsVisible&&t.Text=="Score")&&!All<TextBlock>(movieEditor).Any(IsLastDate),"editor shows Score and honors hidden last-opened setting");Program.CaptureVisual(movieEditor,Path.Combine(root,"movie-editor.png"));movieEditor.Close();
   var book=new Entry{Title="Book",Media="Book",Progress=2,Total=5,Score=8.5,Notes="Keep these notes"};var library=new Library();library.Entries.Add(movie);library.Entries.Add(book);var window=new MainWindow(library);window.Show();window.UpdateLayout();
   check(!All<Button>(window).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Reset filters"),"reset filters button removed");
   check(new EntryRow(movie,()=>{},()=>{}).Score=="8.5"&&new EntryRow(movie,()=>{},()=>{}).ScoreVisibility==Visibility.Visible,"score display omits denominator");
   window.SetLastOpenedVisible(false);window.UpdateLayout();check(!All<TextBlock>(window).Any(IsLastDate),"checkbox hides cover launch dates");Program.CaptureVisual(window,Path.Combine(root,"covers-no-last-opened.png"));
   window.SetView("List");window.UpdateLayout();var grid=(GridView)All<ListView>(window).First().View;var last=grid.Columns.First(c=>Convert.ToString(c.Header)=="LAST OPENED");
   check(last.Width==0&&window.RowFor(movie.Id).LastOpenedVisibility==Visibility.Collapsed,"checkbox hides list date column and cells");
   check(grid.Columns.Any(c=>Convert.ToString(c.Header)=="SCORE")&&window.CurrentSettings().Columns.First(c=>c.Header=="LAST OPENED").Width>0,"Score header and hidden date width preserved");Program.CaptureVisual(window,Path.Combine(root,"list-no-last-opened.png"));
   window.SetLastOpenedVisible(true);window.UpdateLayout();check(last.Width>0&&window.RowFor(movie.Id).LastOpenedVisibility==Visibility.Visible,"date column restores after toggling");window.SetLastOpenedVisible(false);window.Close();
   var reopened=new MainWindow(library);reopened.Show();reopened.UpdateLayout();check(reopened.CurrentSettings().ShowLastOpened==false&&movie.LastOpened.HasValue,"visibility remembered without erasing launch history");reopened.Close();
   string novelJson="{\"data\":{\"Page\":{\"media\":[{\"title\":{\"english\":\"Novel\"},\"coverImage\":{\"extraLarge\":\"https://example.com/novel.jpg\"}}]}}}";
   var novels=CoverCatalog.Parse("AniList",novelJson);var books=CoverCatalog.Parse("Open Library","{\"docs\":[{\"title\":\"Book\",\"cover_i\":42}]}");
   var combined=CoverCatalog.CombineBooks(()=>Task.FromResult(novels),()=>Task.FromResult(books),CancellationToken.None).GetAwaiter().GetResult();
   check(combined.Count==2&&combined.Any(c=>c.Source=="AniList")&&combined.Any(c=>c.Source=="Open Library"),"book searches combine both catalogs");
   var fallback=CoverCatalog.CombineBooks(()=>{throw new System.IO.IOException("offline");},()=>Task.FromResult(books),CancellationToken.None).GetAwaiter().GetResult();check(fallback.Count==1&&fallback.Notice.Contains("AniList"),"one failed book catalog preserves other results");
   check(CoverCatalog.NovelQuery("Title").Contains("format:NOVEL")&&CoverCatalog.Provider("Book").Contains("AniList + Open Library"),"AniList book query requests novels");
   string pdf=Path.Combine(root,"book with spaces.pdf");File.WriteAllText(pdf,"%PDF-1.4\n%%EOF");var document=new Entry{Title="Reading",Media="Book",TargetType="Program or file",Target=pdf};var info=Logic.LaunchInfo(document);
   check(info.FileName==pdf&&info.UseShellExecute&&info.WorkingDirectory==root,"documents use Windows file associations and their folder");
   var fileEditor=new Editor(document);fileEditor.Loaded+=(s,e)=>fileEditor.Save();check(fileEditor.ShowDialog()==true&&fileEditor.Result.Target==pdf&&fileEditor.Result.TargetType=="Program or file","editor accepts documents without exe restriction");
   var executable=new Entry{Title="App",TargetType="Program or file",Target=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName,Arguments="--example"};check(Logic.LaunchInfo(executable).Arguments=="--example","existing executable arguments remain supported");
   bool rejected=false;document.Target=Path.Combine(root,"missing.pdf");try{Logic.LaunchInfo(document);}catch(InvalidOperationException){rejected=true;}check(rejected,"missing documents rejected at launch");
   document.Target=pdf;document.TargetType="RetroArch";rejected=false;try{Logic.LaunchInfo(document);}catch(InvalidOperationException){rejected=true;}check(rejected,"RetroArch still requires an executable");
   File.WriteAllText(Path.Combine(root,"media-options-results.txt"),"PASS: "+count+" media and launcher checks");return 0;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"media-options-results.txt"),ex.ToString());return 1;}
 }
}
public static class EntryUiTests {
 static System.Collections.Generic.IEnumerable<T> All<T>(DependencyObject root) where T:DependencyObject{
  if(root==null)yield break;var item=root as T;if(item!=null)yield return item;
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var child in All<T>(VisualTreeHelper.GetChild(root,i)))yield return child;
 }
 public static int Run(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;int count=0;
  Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
  try{
   var library=new Library();var note=new Entry{Title="Alpha",Media="Anime",Notes="Continue at episode 4.\nKeep the original subtitles.",Start=new DateTime(2026,1,10),Progress=1,Score=7};
   library.Entries.Add(note);library.Entries.Add(new Entry{Title="Beta",Media="Book",Start=new DateTime(2026,1,1),End=new DateTime(2026,1,12),Progress=5});library.Entries.Add(new Entry{Title="Gamma",Media="Anime",Notes="  ",End=new DateTime(2026,1,5),Progress=3,Score=9});
   var window=new MainWindow(library);window.Show();window.UpdateLayout();
   var icons=All<Border>(window).Where(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Notes").ToList();
   check(icons.Count==1&&((TextBlock)icons[0].ToolTip).Text==note.Notes,"cover notes icon shows original multiline text only for nonempty notes");
   window.SetView("List");window.UpdateLayout();var table=All<ListView>(window).First();
   check(window.RowFor(note.Id).NotesVisibility==Visibility.Visible&&window.RowFor(library.Entries[2].Id).NotesVisibility==Visibility.Collapsed,"list notes visibility ignores whitespace");
   var noteIcon=All<Border>(table).First(b=>b.Visibility==Visibility.Visible&&System.Windows.Automation.AutomationProperties.GetName(b)=="Notes");
   var tip=(ToolTip)noteIcon.ToolTip;tip.PlacementTarget=noteIcon;tip.IsOpen=true;tip.UpdateLayout();check(((TextBlock)tip.Content).Text==note.Notes,"list hover tooltip receives full multiline notes");Program.CaptureVisual(tip,Path.Combine(root,"notes-tooltip.png"));tip.IsOpen=false;
   var header=All<GridViewColumnHeader>(table).First(h=>h.Column!=null&&Convert.ToString(h.Column.Header)=="MEDIA");header.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
   check(window.CurrentSettings().Sort=="Media"&&!window.CurrentSettings().SortReversed,"actual header click selects matching sort");header.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));check(window.CurrentSettings().SortReversed,"repeated header click reverses sort");
   window.SortColumn("START");check(table.Items.Cast<EntryRow>().Select(r=>r.Title).SequenceEqual(new[]{"Beta","Alpha","Gamma"}),"start-date header sorts known dates first");
   window.SortColumn("START");check(table.Items.Cast<EntryRow>().Select(r=>r.Title).SequenceEqual(new[]{"Alpha","Beta","Gamma"}),"reversed dates keep unset dates last");
   window.SortColumn("END");check(table.Items.Cast<EntryRow>().Select(r=>r.Title).SequenceEqual(new[]{"Gamma","Beta","Alpha"}),"end-date header sorts values");
   window.SortColumn("SCORE");check(table.Items.Cast<EntryRow>().First().Title=="Gamma"&&table.Items.Cast<EntryRow>().Last().Title=="Beta","rating header puts unrated entries last");
   window.SortColumn("PROGRESS");check(table.Items.Cast<EntryRow>().Select(r=>r.Title).SequenceEqual(new[]{"Beta","Gamma","Alpha"}),"progress header sorts entry counters");
   window.SetEntrySize(1.5);window.UpdateLayout();var row=(ListViewItem)table.ItemContainerGenerator.ContainerFromIndex(0);var title=All<TextBlock>(row).First(t=>t.Text==((EntryRow)table.Items[0]).Title);
   check(title.TransformToAncestor(table).TransformBounds(new Rect(0,0,title.ActualWidth,title.ActualHeight)).Height>title.ActualHeight*1.4,"entry size scales actual title rendering");
   check(All<Button>(row).Any(b=>b.TransformToAncestor(table).TransformBounds(new Rect(0,0,b.ActualWidth,b.ActualHeight)).Height>b.ActualHeight*1.4),"entry size scales entry controls");
   window.Width=1700;window.UpdateLayout();Program.CaptureVisual(window,Path.Combine(root,"scaled-list-notes.png"));window.SortColumn("MEDIA");window.SortColumn("MEDIA");window.Close();
   var restored=new MainWindow(library);restored.Show();restored.UpdateLayout();check(restored.CurrentSettings().Sort=="Media"&&restored.CurrentSettings().SortReversed,"header sort direction survives restart");restored.Close();
   var large=new Library();for(int i=0;i<50;i++)large.Entries.Add(new Entry{Title="Entry "+i,Media=i%2==0?"Anime":"Book",Status=i%3==0?"In progress":"Planned"});
   var scrollWindow=new MainWindow(large,true);scrollWindow.Show();scrollWindow.SetView("List");
   foreach(string grouping in new[]{"None","Media","Status"}){
    scrollWindow.SetGroup(grouping);scrollWindow.UpdateLayout();var scroll=All<ScrollViewer>(All<ListView>(scrollWindow).First()).First();
    check(scroll.ExtentHeight>50*90&&scroll.ViewportHeight>100,"scroll metrics are physical pixels with "+grouping);
    scrollWindow.ScrollList(0);scrollWindow.UpdateLayout();var bar=All<ScrollBar>(scroll).First(b=>b.Orientation==Orientation.Vertical&&b.IsVisible&&b.ActualHeight>0);
    bar.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice,Environment.TickCount,-120){RoutedEvent=Mouse.PreviewMouseWheelEvent});scrollWindow.UpdateLayout();
    check(Math.Abs(scrollWindow.ListOffset-48)<1,"wheel over scrollbar advances gradually with "+grouping);
    var track=(Track)bar.Template.FindName("PART_Track",bar);var pageDown=track.IncreaseRepeatButton;typeof(ButtonBase).GetMethod("OnClick",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(pageDown,null);scrollWindow.UpdateLayout();check(scroll.VerticalOffset>48&&scroll.VerticalOffset<scroll.ScrollableHeight,"track page-down does not jump to bottom with "+grouping+" (offset="+scroll.VerticalOffset+", maximum="+scroll.ScrollableHeight+")");
    double target=scroll.ScrollableHeight*.35;double pixels=(target-bar.Value)/track.ValueFromDistance(0,1);
    track.Thumb.RaiseEvent(new DragStartedEventArgs(0,0){RoutedEvent=Thumb.DragStartedEvent});track.Thumb.RaiseEvent(new DragDeltaEventArgs(0,pixels){RoutedEvent=Thumb.DragDeltaEvent});track.Thumb.RaiseEvent(new DragCompletedEventArgs(0,pixels,false){RoutedEvent=Thumb.DragCompletedEvent});scrollWindow.UpdateLayout();
    check(Math.Abs(scroll.VerticalOffset-target)<1,"scrollbar thumb preserves intermediate position with "+grouping+" (offset="+scroll.VerticalOffset+", target="+target+")");
   }
   scrollWindow.Close();
   var editor=new Editor(note);editor.Show();editor.UpdateLayout();check(!All<Button>(editor).Any(b=>Convert.ToString(b.Content).StartsWith("Adjust cover")),"editor has no manual framing button");editor.Close();
   File.WriteAllText(Path.Combine(root,"entry-ui-results.txt"),"PASS: "+count+" entry UI checks");return 0;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"entry-ui-results.txt"),ex.ToString());return 1;}
 }
}
public static class FeatureTests {
 public static int RunLaunchOptions(string root){Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;int checks=0;Action<bool,string> verify=(ok,name)=>{if(!ok)throw new Exception(name);checks++;};try{
  if(File.Exists(OptionsStore.FileName))File.Delete(OptionsStore.FileName);
  string exe=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName,core=Path.Combine(root,"test core_libretro.dll"),game=Path.Combine(root,"a game.sfc");File.WriteAllText(core,"");File.WriteAllText(game,"");var retro=new Entry{Title="Retro test",Media="Game",TargetType="RetroArch",Target=exe,RetroCore=core,RetroGame=game};var info=Logic.LaunchInfo(retro);verify(info.Arguments=="-L \""+core+"\" \""+game+"\""&&info.WorkingDirectory==Path.GetDirectoryName(exe),"RetroArch quotes paths and uses executable directory");retro.RetroCore=game;bool failed=false;try{Logic.LaunchInfo(retro);}catch{failed=true;}verify(failed,"invalid core rejected");retro.RetroCore=core;retro.RetroGame=game+"missing";failed=false;try{Logic.LaunchInfo(retro);}catch{failed=true;}verify(failed,"missing game rejected");retro.RetroGame=game;
  var edit=new Editor(new Entry{Title="Configured game",Media="Game"});edit.Loaded+=(sender,args)=>{edit.SetRetroArch(exe,core,game);edit.Save();};verify(edit.ShowDialog()==true&&edit.Result.RetroCore==core&&edit.Result.RetroGame==game,"RetroArch editor saves selected files");verify(OptionsStore.Load().RetroArchPath==exe&&OptionsStore.Load().RetroLastCore==core,"RetroArch defaults remembered");
  var vn=new Entry{Title="Visual novel",Media="Visual novel",Progress=99,Total=1};verify(!Logic.HasProgress(vn.Media)&&Logic.Validate(vn)==null&&new EntryRow(vn,()=>{},()=>{}).Progress=="—","visual novel unused progress hidden and ignored");var vnEditor=new Editor(vn);vnEditor.Show();verify(!vnEditor.ProgressVisible,"visual novel editor hides counters");vnEditor.Close();
  var library=new Library();library.Entries.Add(retro);Store.Save(library);verify(Store.Load().Entries[0].RetroCore==core&&Store.Load().Entries[0].RetroGame==game,"RetroArch data roundtrip");var window=new MainWindow(library);window.Show();window.SetEntrySize(1.1);window.SetView("List");window.SetEntrySize(0.85);window.SetCloseAfterLaunch(false);window.Close();var settings=OptionsStore.Load();verify(Math.Abs(settings.CoverScale-1.1)<0.001&&Math.Abs(settings.ListScale-0.85)<0.001&&settings.CloseAfterLaunch==false,"independent sizes and close preference saved");verify(settings.RetroArchPath==exe&&settings.RetroLastCore==core,"main preferences preserve RetroArch defaults");
  var reopened=new MainWindow(Store.Load());reopened.Show();var restored=reopened.CurrentSettings();verify(restored.CoverScale==settings.CoverScale&&restored.ListScale==settings.ListScale&&!restored.CloseAfterLaunch.Value,"sizes and close preference restored");string marker=Path.Combine(root,"stay open marker.txt");var launch=new Entry{Title="Launch",Media="Game",TargetType="Program or file",Target=exe,Arguments="--marker \""+marker+"\""};reopened.Launch(launch);verify(reopened.IsVisible&&launch.LastOpened.HasValue,"unchecked launch keeps window open and records time");reopened.Close();
  var spacing=new MainWindow(library,true);spacing.Show();spacing.SetView("List");spacing.UpdateLayout();var table=FindList(spacing);var row=(System.Windows.Controls.ListViewItem)table.ItemContainerGenerator.ContainerFromIndex(0);double compactHeight=row.ActualHeight;double compactCover=((EntryRow)table.Items[0]).CoverHeight;spacing.SetEntrySize(1.5);spacing.UpdateLayout();row=(System.Windows.Controls.ListViewItem)table.ItemContainerGenerator.ContainerFromIndex(0);verify(row.ActualHeight>compactHeight&&((EntryRow)table.Items[0]).CoverHeight>compactCover&&table.LayoutTransform.Value.IsIdentity,"list slider adjusts row height and cover size while the table stays unscaled");double beforeWidth=((System.Windows.Controls.GridView)table.View).Columns.Sum(c=>c.Width);spacing.Width=1800;spacing.UpdateLayout();double afterWidth=((System.Windows.Controls.GridView)table.View).Columns.Sum(c=>c.Width);verify(afterWidth>beforeWidth&&Math.Abs(afterWidth-table.ActualWidth)<25,"columns fill wider window");spacing.Close();
  File.WriteAllText(Path.Combine(root,"launch-options-results.txt"),"PASS: "+checks+" launch options checks");return 0;
 }catch(Exception ex){File.WriteAllText(Path.Combine(root,"launch-options-results.txt"),ex.ToString());return 1;}}
 static System.Windows.Controls.ListView FindList(DependencyObject root){var list=root as System.Windows.Controls.ListView;if(list!=null)return list;for(int i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);i++){list=FindList(System.Windows.Media.VisualTreeHelper.GetChild(root,i));if(list!=null)return list;}return null;}
 static int count;static void Check(bool condition,string name){if(!condition)throw new Exception("FAIL: "+name);count++;}
 public static int Run(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;string report=Path.Combine(root,"feature-test-results.txt");
  try{
   if(File.Exists(OptionsStore.FileName))File.Delete(OptionsStore.FileName);
   var anime=new Entry{Title="Un anime",Media="Anime",Progress=0,Total=2};Check(!Logic.CanAdjustProgress(anime,-1)&&Logic.CanAdjustProgress(anime,1),"progress lower boundary");anime.Progress=2;Check(!Logic.CanAdjustProgress(anime,1),"known total boundary");anime.Total=0;Check(Logic.CanAdjustProgress(anime,1),"unknown total");anime.Progress=int.MaxValue;Check(!Logic.CanAdjustProgress(anime,1),"overflow prevented");anime.Progress=0;anime.Total=2;Check(!Logic.HasQuickProgress("Game")&&!Logic.HasQuickProgress("Other")&&Logic.HasQuickProgress("Book"),"media-specific counters");
   var editor=new Editor(anime);editor.Show();editor.UpdateLayout();editor.SetStatus("Completed");Check(editor.EndDate==DateTime.Today,"completion date is today");editor.SetStatus("On hold");Check(editor.EndDate==null,"undo completion");editor.SetStatus("Completed");editor.EndDate=DateTime.Today.AddDays(-3);editor.SetStatus("On hold");Check(editor.EndDate==DateTime.Today.AddDays(-3),"manual date preserved");editor.Close();
   var historical=anime.Clone();historical.Status="Completed";historical.End=DateTime.Today.AddDays(-20);var existing=new Editor(historical);existing.Show();Check(existing.EndDate==historical.End,"historical completion date preserved");existing.Close();
   var modal=new Editor(anime);modal.Loaded+=(s,e)=>{modal.SetStatus("Completed");modal.Save();};Check(modal.ShowDialog()==true&&modal.Result.End==DateTime.Today,"completion saved by editor");Check(anime.Status=="Planned"&&anime.End==null,"editor draft does not alter original");
   var library=new Library();library.Entries.Add(anime);library.Entries.Add(new Entry{Title="Un libro",Media="Book"});library.Entries.Add(new Entry{Title="Un juego",Media="Game"});for(int i=0;i<30;i++)library.Entries.Add(new Entry{Title="Serie "+i.ToString("00"),Media="TV series",Total=12});Store.Save(library);
   var main=new MainWindow(library);main.Show();main.SetView("List");main.UpdateLayout();main.RowFor(anime.Id).Increment.Execute(null);Check(anime.Progress==1&&Store.Load().Entries.Single(e=>e.Id==anime.Id).Progress==1,"plus saves immediately");main.RowFor(anime.Id).Increment.Execute(null);Check(anime.Progress==2&&!main.RowFor(anime.Id).Increment.CanExecute(null),"plus disabled at total");main.RowFor(anime.Id).Increment.Execute(null);Check(anime.Progress==2,"disabled command does not change progress");
   var editable=anime.Clone();editable.Total=3;
   var correction=new Editor(editable){Owner=main};
   correction.Loaded+=(s,e)=>{
    var current=OptionTestTools.Find<System.Windows.Controls.TextBox>(correction).Single(box=>box.Text=="2");
    current.Text="1";correction.Save();
   };
   Check(correction.ShowDialog()==true&&correction.Result.Progress==1&&editable.Progress==2,"Edit can lower progress without mutating the original draft");
   main.ScrollList(15);double offset=main.ListOffset;main.AdjustProgress(library.Entries[15],1);Check(Math.Abs(main.ListOffset-offset)<0.01,"scroll position preserved");main.SetFilters("Un",new[]{"Anime","Book"},new[]{"Planned","On hold"});main.SetSort("Title");main.Width=900;main.Height=650;
   string before=File.ReadAllText(Store.FileName),backup=File.ReadAllText(Store.FileName+".bak");main.Close();Check(before==File.ReadAllText(Store.FileName)&&backup==File.ReadAllText(Store.FileName+".bak"),"preferences separate from library and backup");var options=OptionsStore.Load();Check(options.ViewMode=="List"&&options.Sort=="Title"&&options.Search=="Un","view sort and title search remembered");Check(options.Media.SequenceEqual(new[]{"Anime","Book"})&&options.States.SequenceEqual(new[]{"On hold","Planned"}),"multiple filters remembered");Check(options.HasBounds&&options.Width==900&&options.Height==650,"window bounds remembered");
   var reopened=new MainWindow(Store.Load());reopened.Show();reopened.UpdateLayout();Check(reopened.IsListVisible&&reopened.ListCount==2,"filtered list restored");reopened.ResetFilters();Check(reopened.ListCount==33,"reset filters shows all entries");reopened.SetFilters("",new string[0],Logic.States);reopened.Close();var none=new MainWindow(Store.Load());none.Show();Check(none.ListCount==0&&none.CurrentSettings().Media.Count==0,"empty selection persists");none.Close();
   var maxOptions=OptionsStore.Load();maxOptions.Maximized=true;OptionsStore.Save(maxOptions);var max=new MainWindow(Store.Load());max.Show();max.UpdateLayout();Check(max.WindowState==WindowState.Maximized,"maximized state restored");var bounds=max.CurrentSettings();Check(bounds.Width==900&&bounds.Height==650,"normal restore bounds preserved");max.WindowState=WindowState.Minimized;max.Close();Check(OptionsStore.Load().Maximized,"minimized close preserves previous maximized state");
   OptionsStore.Save(new ViewSettings{Search="#Title"});Check(OptionsStore.Load().Search=="#Title","title searches preserved");File.WriteAllText(OptionsStore.FileName,"broken settings");Check(OptionsStore.Load().Media==null&&Store.Load().Entries.Count==33,"invalid preferences cannot damage library");
   var novel=new Entry{Title="Light novel test",Media="Book",Progress=1,Total=3};Check(Logic.Media.Contains(novel.Media)&&Logic.Unit(novel.Media)=="Volumes"&&Logic.HasQuickProgress(novel.Media)&&Logic.CanAdjustProgress(novel,1),"light novels support volume counters");var novelLibrary=new Library();novelLibrary.Entries.Add(novel);Store.Save(novelLibrary);Check(Logic.Query(Store.Load().Entries,"","Book","Planned","Title").Count()==1&&CoverCatalog.Provider(novel.Media).Contains("Open Library"),"light novels persist filter and use book covers");var iconWindow=new Editor(novel);Check(iconWindow.Icon!=null,"embedded window icon loaded");iconWindow.Close();
   File.WriteAllText(report,"PASS: "+count+" feature checks\r\nCounters, completion dates, preferences, geometry and persistence.");return 0;
  }catch(Exception ex){File.WriteAllText(report,ex.ToString());return 1;}
 }
}
}
