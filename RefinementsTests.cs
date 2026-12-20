using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BacklauncherApp {
// Inspect controls in inactive tabs as well; selected tabs are also rendered below.
public static class OptionTestTools {
 static IEnumerable<DependencyObject> Walk(DependencyObject root,HashSet<DependencyObject> seen){
  if(root==null||!seen.Add(root))yield break;yield return root;
  foreach(var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())foreach(var node in Walk(child,seen))yield return node;
  if(root is Visual||root is System.Windows.Media.Media3D.Visual3D)for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var node in Walk(VisualTreeHelper.GetChild(root,i),seen))yield return node;
 }
 public static IEnumerable<T> Find<T>(DependencyObject root) where T:DependencyObject{return Walk(root,new HashSet<DependencyObject>()).OfType<T>();}
 public static TabItem Select(Window window,string header){var tabs=Find<TabControl>(window).Single();var item=tabs.Items.Cast<TabItem>().Single(t=>Convert.ToString(t.Header)==header);tabs.SelectedItem=item;window.UpdateLayout();return item;}
}
public partial class MainWindow {
 public static int RefinementsTest(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;int checks=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);checks++;};
  try{
   var data=new Library();data.Entries.Add(new Entry{Title="Appearance check",Media="Anime",Status="In progress"});var main=new MainWindow(data);main.Show();main.UpdateLayout();
   check(!main.HideSearchBox&&main.searchContainer.IsVisible,"search remains visible by default");main.search.Text="Not found";main.HideSearchBox=true;main.UpdateLayout();check(!main.searchContainer.IsVisible&&main.search.Text=="","hiding search clears an invisible title filter");main.HideSearchBox=false;main.UpdateLayout();check(main.searchContainer.IsVisible,"search can be shown again");
   main.SetView("List");main.Edit(data.Entries[0]);main.UpdateLayout();
   ThemeColors.Apply(new[]{new ColorSetting{Key="#11141D",Hex="#18202A"},new ColorSetting{Key="#1C2130",Hex="#212B39"},new ColorSetting{Key="#353E50",Hex="#607080"},new ColorSetting{Key="#465267",Hex="#A06030"},new ColorSetting{Key="#86BCE8",Hex="#72AADD"},new ColorSetting{Key="#BBDDEB",Hex="#CCBBAA"},new ColorSetting{Key="#2A3547",Hex="#37495A"}});
   main.UpdateLayout();check(((SolidColorBrush)main.editorPanel.Background).Color==((SolidColorBrush)main.Background).Color,"side editor follows the window background color");check(ReferenceEquals(OptionTestTools.Find<TextBox>(main.editorPanel).First().Background,UI.Brush("InputBackground")),"side editor inputs follow input colors");check(((SolidColorBrush)UI.StatusColor("In progress")).Color.ToString()=="#FF72AADD"&&!ReferenceEquals(UI.StatusColor("In progress"),UI.Accent),"In progress has its own customizable blue");
   check(ReferenceEquals(main.media.Children.OfType<Button>().Single().Background,UI.FilterButton)&&ReferenceEquals(main.state.Children.OfType<Button>().Single().Background,UI.FilterButton)&&ReferenceEquals(main.sort.Background,UI.FilterButton)&&ReferenceEquals(main.groupBy.Background,UI.FilterButton),"all four top filters share one color");
   main.CloseInline(false);main.SetGroup("Status");main.UpdateLayout();check(ReferenceEquals(main.table.Resources["ListGroupSeparator"],UI.GroupLine)&&!ReferenceEquals(UI.GroupLine,UI.Line),"group divider is independent of borders");
   var options=new AboutWindow{Owner=main};options.Show();options.UpdateLayout();var tabs=OptionTestTools.Find<TabControl>(options).Single();check(tabs.Items.Cast<TabItem>().Select(t=>Convert.ToString(t.Header)).SequenceEqual(new[]{"Settings","Cover view","List view","Colors","Font"}),"dedicated view tabs");
   var inline=OptionTestTools.Find<CheckBox>(options).Single(c=>Convert.ToString(c.Content)=="Edit entries in a right-side panel");check(Convert.ToString(((FrameworkElement)inline.Parent).Tag)=="SettingsSection:General","one shared editor checkbox lives in Settings");inline.IsChecked=false;check(!main.InlineEditor&&main.CurrentSettings().ListInlineEditor==false&&main.CurrentSettings().CoverInlineEditor==false,"one editor preference controls both views");inline.IsChecked=true;
   var visibleChecks=OptionTestTools.Find<CheckBox>((DependencyObject)inline.Parent).Where(c=>c.IsVisible).OrderBy(c=>c.TranslatePoint(new Point(),options).Y).ToArray();check(visibleChecks.Zip(visibleChecks.Skip(1),(a,b)=>Math.Abs(b.TranslatePoint(new Point(),options).Y-a.TranslatePoint(new Point(),options).Y-a.ActualHeight-6)<1).All(ok=>ok),"visible Settings checkboxes have consistent spacing");
   foreach(string tab in new[]{"Settings","Cover view","List view","Colors"}){OptionTestTools.Select(options,tab);ReviewTests.Pump(40);Program.CaptureVisual(options,Path.Combine(root,tab.Replace(' ','-')+".png"));}
   OptionTestTools.Select(options,"Settings");var hide=OptionTestTools.Find<CheckBox>(options).Single(c=>Convert.ToString(c.Content)=="Hide search box");hide.IsChecked=true;main.UpdateLayout();check(main.HideSearchBox&&!main.searchContainer.IsVisible,"settings checkbox hides search");options.Close();OptionsStore.Save(main.CurrentSettings());main.Close();var restored=new MainWindow(data);check(restored.HideSearchBox,"hidden search preference persists");restored.Close();
   check(SteamResultFilter.ParseType("101","{\"101\":{\"success\":true,\"data\":{\"type\":\"dlc\"}}}")=="dlc"&&SteamResultFilter.ParseType("101","{\"101\":{\"success\":false}}") == null,"Steam metadata distinguishes DLC from unavailable metadata");
   SteamResultFilter.ClearCache();int requests=0,active=0,maximum=0;var items=new[]{new CoverResult{AppId="101",Title="A"},new CoverResult{AppId="102",Title="A expansion"},new CoverResult{AppId="103",Title="DLC in a legitimate title"}};
   Func<string,CancellationToken,Task<string>> read=async(id,token)=>{Interlocked.Increment(ref requests);int now=Interlocked.Increment(ref active);maximum=Math.Max(maximum,now);try{await Task.Delay(20,token);return id=="102"?"dlc":"game";}finally{Interlocked.Decrement(ref active);}};
   var found=SteamResultFilter.Filter(items,CancellationToken.None,read).GetAwaiter().GetResult();check(found.Select(i=>i.AppId).SequenceEqual(new[]{"101","103"}),"DLCs are excluded by type and games are not guessed from titles");check(maximum<=3,"Steam metadata concurrency is bounded");SteamResultFilter.Filter(items,CancellationToken.None,read).GetAwaiter().GetResult();check(requests==3,"repeated Steam results reuse metadata cache");
   SteamResultFilter.ClearCache();var partial=SteamResultFilter.Filter(items,CancellationToken.None,(id,token)=>{if(id=="102")throw new IOException();return Task.FromResult("game");}).GetAwaiter().GetResult();check(partial.Count==3&&partial.Notice.Contains("could not"),"unknown Steam type remains available with an honest notice");
   SteamResultFilter.ClearCache();var limited=SteamResultFilter.Filter(items,CancellationToken.None,async(id,token)=>{await Task.Delay(1000,token);return "game";},25).GetAwaiter().GetResult();check(limited.Count==3&&limited.Notice.Contains("could not"),"metadata timeout does not lose all search results");
   bool cancelled=false;try{SteamResultFilter.Filter(items,new CancellationToken(true),read).GetAwaiter().GetResult();}catch(OperationCanceledException){cancelled=true;}check(cancelled,"explicit cancellation propagates");
   File.WriteAllText(Path.Combine(root,"refinements-results.txt"),"PASS: "+checks+" appearance, settings and Steam filtering checks");return 0;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"refinements-results.txt"),ex.ToString());return 1;}finally{ThemeColors.Apply(null);SteamResultFilter.ClearCache();}
 }
}
}
