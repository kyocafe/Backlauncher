using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BacklauncherApp {
public static class SteamIds {public static bool ValidId(string text){uint value;return !string.IsNullOrWhiteSpace(text)&&text.All(c=>c>='0'&&c<='9')&&uint.TryParse(text,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out value)&&value>0;}}
public class SteamSearchWindow:Window {
 public static int Test(string root,string fixture){Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;try{
  var game=new CoverResult{Title="Different title",AppId="570"};string image=CoverFiles.SaveImage(Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///ywAAAAAAQABAAACAUwAOw=="));
  var original=new Entry{Title="My title",Media="Visual novel",Cover=image,CoverZoom=2,CoverX=.2,CoverY=.8,Notes="Keep",Status="On hold",TargetType="Steam"};
  var picker=new SteamSearchWindow("",false);picker.Populate(new[]{game},false);picker.Show();picker.UpdateLayout();if(picker.rows.Children.Count!=1)throw new Exception("Missing search result");if(picker.status.IsVisible||OptionTestTools.Find<TextBlock>(picker).Any(t=>t.Text.StartsWith("Search by name and select")))throw new Exception("Steam search taglines remain visible");Program.CaptureVisual(picker,Path.Combine(root,"steam-clean.png"));picker.Close();
  var editor=new Editor(original);editor.Loaded+=(s,e)=>{editor.ApplySteamSelection(game);editor.Save();};if(editor.ShowDialog()!=true)throw new Exception("Save failed");var saved=editor.Result;
  if(saved.Title!=original.Title||saved.Media!=original.Media||saved.Cover!=image||saved.CoverZoom!=2||saved.CoverX!=.2||saved.CoverY!=.8||saved.Notes!=original.Notes||saved.Status!=original.Status||saved.Target!="570")throw new Exception("Steam selection changed entry metadata");
  if(Logic.LaunchInfo(saved).FileName!="steam://rungameid/570")throw new Exception("Wrong launch ID");
  var blank=new Entry{Title="Later",TargetType="Steam",Target=""};if(Logic.Validate(blank)!=null)throw new Exception("Empty ID rejected");bool blocked=false;try{Logic.LaunchInfo(blank);}catch(InvalidOperationException){blocked=true;}if(!blocked)throw new Exception("Empty ID launched");blank.Target="invalid";if(Logic.Validate(blank)==null)throw new Exception("Invalid ID accepted");
  Store.Save(new Library{Entries=new List<Entry>{saved}});if(Store.Load().Entries[0].Cover!=image)throw new Exception("Cover not preserved");
  File.WriteAllText(Path.Combine(root,"steam-search-test-results.txt"),"PASS: ID-only selection preserves title, media, cover, framing, notes and state; launch and validation checks.");return 0;
 }catch(Exception ex){File.WriteAllText(Path.Combine(root,"steam-search-test-results.txt"),ex.ToString());return 1;}}
 readonly TextBox query;readonly StackPanel rows;readonly TextBlock status;readonly Button search;readonly CancellationTokenSource cancel=new CancellationTokenSource();bool closed,busy;
 public CoverResult SelectedGame{get;private set;}
 public SteamSearchWindow(string title,bool autoSearch=true){UI.ConfigureWindow(this);Title="Search Steam";Width=740;Height=630;MinWidth=580;MinHeight=400;WindowStartupLocation=WindowStartupLocation.CenterOwner;var root=new DockPanel{Margin=new Thickness(24)};Content=root;var top=new StackPanel();top.Children.Add(UI.Serif("Find a game on Steam",26));var bar=new DockPanel();search=UI.Button("Search",()=>Search(),true);search.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(search,Dock.Right);bar.Children.Add(search);query=new TextBox{Text=title??"",ToolTip="Game title"};query.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){Search();e.Handled=true;}};bar.Children.Add(query);top.Children.Add(bar);DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);status=UI.Label("",12,UI.Muted);status.Visibility=Visibility.Collapsed;status.Margin=new Thickness(0,14,0,0);DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);rows=new StackPanel{Margin=new Thickness(0,16,0,0)};root.Children.Add(new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});if(autoSearch)Loaded+=(s,e)=>{if(!string.IsNullOrWhiteSpace(query.Text))Search();};Closed+=(s,e)=>{closed=true;cancel.Cancel();};KeyDown+=(s,e)=>{if(e.Key==Key.Escape)Close();};}
 void SetStatus(string message){status.Text=message;status.Visibility=string.IsNullOrEmpty(message)?Visibility.Collapsed:Visibility.Visible;}
 async void Search(){if(busy||closed)return;if(string.IsNullOrWhiteSpace(query.Text)){SetStatus("Enter a game title.");return;}busy=true;search.IsEnabled=false;rows.IsEnabled=false;SetStatus("Searching Steam…");try{var games=await CoverCatalog.SearchSteam(query.Text,cancel.Token);if(!closed){Populate(games,true);SetStatus(rows.Children.Count==0?"No results. Try another title.":"");}}catch(OperationCanceledException){if(!closed)SetStatus("Search timed out. Try again.");}catch(Exception ex){if(!closed)SetStatus("Could not search Steam. Check your connection and try again. "+ex.Message);}finally{busy=false;if(!closed){search.IsEnabled=true;rows.IsEnabled=true;}}}
 internal void Populate(IEnumerable<CoverResult> results,bool thumbnails){rows.Children.Clear();foreach(var result in results.Where(x=>SteamIds.ValidId(x.AppId))){var item=result;var grid=new Grid{Margin=new Thickness(0,0,0,12)};grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(115)});grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(110)});var image=new Image{Height=65,Width=105,Stretch=Stretch.Uniform,Margin=new Thickness(0,0,10,0)};grid.Children.Add(image);var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,0,12,0)};text.Children.Add(UI.Label(item.Title,15,UI.Text));text.Children.Add(UI.Label("App ID: "+item.AppId,11,UI.Muted));Grid.SetColumn(text,1);grid.Children.Add(text);var use=UI.Button("Use ID",()=>Select(item),true);use.Margin=new Thickness(0);use.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(use,2);grid.Children.Add(use);rows.Children.Add(grid);if(thumbnails)LoadThumbnail(item,image);}}
 async void LoadThumbnail(CoverResult item,Image image){try{string url=string.IsNullOrWhiteSpace(item.FallbackUrl)?item.Thumbnail:item.FallbackUrl;var bytes=await CoverFiles.Download(url,cancel.Token);if(!closed)image.Source=CoverFiles.Image(bytes,210);}catch{}}
 void Select(CoverResult item){if(busy||closed)return;SelectedGame=item;DialogResult=true;}
}
}
