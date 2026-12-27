using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace BacklauncherApp {
public static class CoverCleanup {
 public static List<string> Unused(Library library){
  var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var entry in library.Entries.Concat(library.LastDeleted==null?new Entry[0]:new[]{library.LastDeleted}).Concat(library.DeletedBatch==null?Enumerable.Empty<Entry>():library.DeletedBatch.Select(x=>x.Entry)))if(!string.IsNullOrWhiteSpace(entry.Cover))used.Add(Path.GetFullPath(Store.ResolveCover(entry.Cover)));
  string root=Path.GetFullPath(Store.CoversRoot);
  if(!Directory.Exists(root)||(File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)return new List<string>();
  var extensions=new HashSet<string>(new[]{".png",".jpg",".jpeg",".webp",".bmp",".gif"},StringComparer.OrdinalIgnoreCase);
  return Directory.GetFiles(root).Where(p=>extensions.Contains(Path.GetExtension(p))&&!used.Contains(Path.GetFullPath(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)==0).ToList();
 }
}
public partial class MainWindow {
 System.Windows.Threading.DispatcherTimer searchTimer;
 void ScheduleSearchRefresh(){
  if(!ready)return;
  if(searchTimer==null){searchTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};searchTimer.Tick+=(s,e)=>{searchTimer.Stop();Refresh();};Closed+=(s,e)=>searchTimer.Stop();}
  searchTimer.Stop();if(string.IsNullOrWhiteSpace(search.Text)){Refresh();return;}searchTimer.Start();
 }
 public static int ResizeTrialTest(string root){Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;try{var library=new Library();for(int i=0;i<120;i++)library.Entries.Add(new Entry{Title="Entry "+i,Media=i%2==0?"Anime":"Book"});var main=new MainWindow(library,true);main.Show();main.SetView("List");main.UpdateLayout();var style=main.table.ItemContainerStyle;var log=new System.Collections.Generic.List<string>();
  main.draggingSize=true;for(int i=0;i<16;i++){main.SetEntrySize(.75+i*.05);main.UpdateLayout();if(Math.Abs(main.RowFor(library.Entries[0].Id).Scale-(.75+i*.05))>.001)throw new Exception("Ungrouped drag must update live");}if(!ReferenceEquals(style,main.table.ItemContainerStyle))throw new Exception("Row style was recreated");
  main.draggingSize=false;main.SetGroup("Media");main.SetEntrySize(.75);main.UpdateLayout();main.draggingSize=true;for(int i=0;i<16;i++)main.SetEntrySize(.75+i*.05);if(main.RowFor(library.Entries[0].Id).Scale!=.75)throw new Exception("Heavy grouped drag should wait for pause");ReviewTests.Pump(300);main.UpdateLayout();if(main.RowFor(library.Entries[0].Id).Scale!=1.5)throw new Exception("Pause did not apply size");main.SetEntrySize(1);main.draggingSize=false;main.FlushEntryResize();if(main.RowFor(library.Entries[0].Id).Scale!=1)throw new Exception("Release lost final size");log.Add("PASS: live resize, retained style, grouped pause and release");
  foreach(int progress in new[]{0,5}){var card=main.Card(new Entry{Title="Cover check",Media="Anime",Progress=progress,Total=700,Score=8});var host=new Window{Width=260,Height=650,Content=card};host.Show();host.UpdateLayout();var details=TrialVisuals<DockPanel>(card).First(p=>p.MinHeight==28);var score=(FrameworkElement)details.Children[0];if(DockPanel.GetDock(score)!=Dock.Right||Math.Abs(score.TranslatePoint(new Point(),details).X+score.ActualWidth-details.ActualWidth)>1)throw new Exception("Score is not aligned right");if(progress==0&&TrialVisuals<TextBlock>(card).Any(t=>t.Text=="0 / 700"))throw new Exception("Zero progress visible");Program.CaptureVisual(host,Path.Combine(root,"cover-"+progress+".png"));host.Close();}log.Add("PASS: zero progress hidden and scores aligned right");main.Close();File.WriteAllLines(Path.Combine(root,"resize-results.txt"),log);return 0;
 }catch(Exception ex){File.WriteAllText(Path.Combine(root,"resize-results.txt"),ex.ToString());return 1;}}
 bool draggingSize;System.Windows.Threading.DispatcherTimer resizeTimer;
 void RequestEntryResize(){if(draggingSize&&currentView=="List"&&Convert.ToString(groupBy.SelectedItem)!="None"&&table.Items.Count>40){if(resizeTimer==null){resizeTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};resizeTimer.Tick+=(s,e)=>FlushEntryResize();}resizeTimer.Stop();resizeTimer.Start();}else FlushEntryResize();}
 void FlushEntryResize(){if(resizeTimer!=null)resizeTimer.Stop();ApplySize();}
 void SetOptionsIcon(){optionsButton.Background=Brushes.Transparent;optionsButton.BorderThickness=new Thickness(0);optionsButton.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"Button\"><Border x:Name=\"hit\" Background=\"Transparent\" Padding=\"{TemplateBinding Padding}\"><ContentPresenter HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\"/></Border><ControlTemplate.Triggers><Trigger Property=\"IsMouseOver\" Value=\"True\"><Setter TargetName=\"hit\" Property=\"Opacity\" Value=\"0.7\"/></Trigger><Trigger Property=\"IsKeyboardFocused\" Value=\"True\"><Setter TargetName=\"hit\" Property=\"Opacity\" Value=\"0.7\"/></Trigger></ControlTemplate.Triggers></ControlTemplate>");optionsButton.Content=UI.Icon("M 9,1 L 13,1 14,4 16,5 19,4 21,8 19,10 19,13 21,15 19,19 16,18 14,19 13,22 9,22 8,19 6,18 3,19 1,15 3,13 3,10 1,8 3,4 6,5 8,4 Z M 15,11.5 A 4,4 0 1 1 7,11.5 A 4,4 0 1 1 15,11.5",19,false,UI.Text);optionsButton.ToolTip="More options";System.Windows.Automation.AutomationProperties.SetName(optionsButton,"More options");}
 bool shareGroupRows=true;double listFontScale=1,coverFontScale=1;
 double ColumnScale{get{return Math.Max(listScale,(.6+.6*listScale)*listFontScale);}}
 internal bool ShareGroupRows{get{return shareGroupRows;}set{shareGroupRows=value;groupedCards.ShareRows=value;ScheduleSettings();}}
 internal double ListFontScale{get{return listFontScale;}set{listFontScale=Math.Max(.85,Math.Min(1.5,value));Refresh();}}
 internal double CoverFontScale{get{return coverFontScale;}set{coverFontScale=Math.Max(.85,Math.Min(1.5,value));Refresh();}}
 internal bool CanRestore{get{return data.LastDeleted!=null||(data.DeletedBatch!=null&&data.DeletedBatch.Count>0);}}
 static void ScaleCardText(DependencyObject root,double factor){if(factor==1)return;var text=root as TextBlock;if(text!=null&&text.ReadLocalValue(TextBlock.FontSizeProperty)!=DependencyProperty.UnsetValue)text.FontSize*=factor;var button=root as Button;if(button!=null)button.FontSize=14*factor;foreach(object child in LogicalTreeHelper.GetChildren(root)){var node=child as DependencyObject;if(node!=null)ScaleCardText(node,factor);}}
 static IEnumerable<T> TrialVisuals<T>(DependencyObject root) where T:DependencyObject {var match=root as T;if(match!=null)yield return match;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var child in TrialVisuals<T>(VisualTreeHelper.GetChild(root,i)))yield return child;}
 public static int OptionsTest(string root){Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;try{
  int checks=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);checks++;};
  var library=new Library();foreach(string state in Logic.States)library.Entries.Add(new Entry{Title=state,Media="Anime",Status=state,Progress=1,Total=12});
  foreach(var entry in library.Entries)check(new EntryRow(entry,()=>{},()=>{}).QuickVisibility==((entry.Status=="Planned"||entry.Status=="Completed"||entry.Status=="Dropped")?Visibility.Collapsed:Visibility.Visible),"state controls quick progress");
  check(Logic.States.Select(s=>UI.StatusColor(s).ToString()).Distinct().Count()==6,"six distinct state colors");
  check(new[]{"Anime","Manga","Visual novel"}.Select(s=>UI.MediaColor(s).ToString()).Distinct().Count()==3,"distinct media colors");
  var main=new MainWindow(library,true);main.Show();main.UpdateLayout();
  foreach(var toggle in main.OptionChecks)check(toggle.Parent==null,"preference absent from footer");
  for(int i=0;i<2;i++){var options=new AboutWindow{Owner=main};options.Show();options.UpdateLayout();foreach(var toggle in main.OptionChecks)check(toggle.Parent!=null,"preference in options");options.Close();foreach(var toggle in main.OptionChecks)check(toggle.Parent==null,"options can be reopened");}
  main.SetView("List");main.SetEntrySize(.75);library.Entries[0].Progress=500;library.Entries[0].Total=700;
  foreach(double font in new[]{.85,1.0,1.5}){main.ListFontScale=font;main.UpdateLayout();ReviewTests.Pump(100);var counter=TrialVisuals<TextBlock>(main.table).First(t=>t.Text=="500 / 700");check(double.IsPositiveInfinity(counter.MaxWidth)&&counter.DesiredSize.Width<=counter.ActualWidth+counter.Margin.Left+counter.Margin.Right+1,"long progress fits at font scale "+font);foreach(var actionButton in TrialVisuals<Button>(main.table).Where(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Open")){var label=(FrameworkElement)actionButton.Content;check(label.DesiredSize.Width+actionButton.Padding.Left+actionButton.Padding.Right<=actionButton.ActualWidth+1,"Open button accommodates text at "+font);}}
  main.ListFontScale=1;main.UpdateLayout();Program.CaptureVisual(main,Path.Combine(root,"trial-list-buttons.png"));
  main.CoverFontScale=1.25;check(main.ListFontScale==1,"cover font does not change list font");main.ShareGroupRows=false;OptionsStore.Save(main.CurrentSettings());var savedOptions=OptionsStore.Load();check(savedOptions.ShareGroupRows==false&&savedOptions.ListFontScale==1&&savedOptions.CoverFontScale==1.25,"layout and font preference saved");main.SetView("Covers");main.SetGroup("Status");main.UpdateLayout();check(main.groupedCards.Children.Cast<FrameworkElement>().Skip(1).All(b=>b.TranslatePoint(new Point(),main.groupedCards).X==0),"vertical grouping uses separate rows");main.ShareGroupRows=true;main.UpdateLayout();var optionsPreview=new AboutWindow{Owner=main};optionsPreview.Show();ReviewTests.Pump(100);optionsPreview.UpdateLayout();Program.CaptureVisual(optionsPreview,Path.Combine(root,"trial-options.png"));optionsPreview.Close();
  check(main.undoDelete.Visibility==Visibility.Collapsed,"restore absent from footer");var original=library.Entries.Select(e=>e.Id).ToArray();main.BeginBulk();check(main.undoDelete.Visibility==Visibility.Visible&&Convert.ToString(main.undoDelete.Content)=="Cancel","bulk cancel remains available");main.SelectBulk(original[1],true);main.SetView("List");check(main.bulkSelection.Contains(original[1]),"selection survives view change");main.SelectBulk(original[4],true);main.DeleteSelected();check(library.Entries.Count==4&&!main.bulkMode,"bulk deletion commits and leaves selection mode");
  Store.Save(library);var persisted=Store.Load();check(persisted.DeletedBatch.Count==2,"batch undo persists");var restoreWindow=new AboutWindow{Owner=main};restoreWindow.Show();ReviewTests.Pump(100);var restoreButton=TrialVisuals<Button>(restoreWindow).First(b=>Convert.ToString(b.Content)=="Restore last deleted");check(restoreButton.IsEnabled,"restore available in more options");restoreButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(!restoreButton.IsEnabled,"restore disables after use");restoreWindow.Close();check(library.Entries.Select(e=>e.Id).SequenceEqual(original),"bulk undo restores all entries in order");
  main.BeginBulk();main.SelectBulk(original[0],true);main.EndBulk();check(library.Entries.Count==6&&main.bulkSelection.Count==0,"cancel keeps entries");
  Directory.CreateDirectory(Store.CoversRoot);string keep=Path.Combine(Store.CoversRoot,"keep.png"),unused=Path.Combine(Store.CoversRoot,"unused.png"),other=Path.Combine(Store.CoversRoot,"notes.txt");File.WriteAllText(keep,"fixture");File.WriteAllText(unused,"fixture");File.WriteAllText(other,"not an image");library.Entries[0].Cover=keep;
  check(CoverCleanup.Unused(library).SequenceEqual(new[]{unused}),"cleanup only targets unused images");library.LastDeleted=new Entry{Cover=unused};check(CoverCleanup.Unused(library).Count==0,"cleanup preserves undo cover");library.LastDeleted=null;library.DeletedBatch=new List<RemovedEntry>{new RemovedEntry{Entry=new Entry{Cover=unused}}};check(CoverCleanup.Unused(library).Count==0,"cleanup preserves bulk undo cover");
  var date=new DatePicker();UI.CalendarField(date);var dateWindow=new Window{Content=date,Width=300,Height=150};dateWindow.Show();ReviewTests.Pump(100);dateWindow.UpdateLayout();var button=(FrameworkElement)date.Template.FindName("PART_Button",date);check(button.Visibility==Visibility.Collapsed,"calendar icon hidden");var text=(System.Windows.Controls.Primitives.DatePickerTextBox)date.Template.FindName("PART_TextBox",date);text.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,System.Windows.Input.MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonDownEvent});ReviewTests.Pump(100);check(!date.IsDropDownOpen,"calendar waits for release instead of stealing mouse-down capture");text.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,System.Windows.Input.MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonUpEvent});ReviewTests.Pump(250);check(date.IsDropDownOpen,"click field opens calendar");date.IsDropDownOpen=false;dateWindow.Close();main.Close();
  File.WriteAllText(Path.Combine(root,"options-ui-test-results.txt"),"PASS: "+checks+" options, selection, restore, cleanup, calendar and palette checks.");return 0;
 }catch(Exception ex){File.WriteAllText(Path.Combine(root,"options-ui-test-results.txt"),ex.ToString());return 1;}}
 Button optionsButton;bool bulkMode;readonly HashSet<string> bulkSelection=new HashSet<string>();
 internal IEnumerable<CheckBox> OptionChecks{get{return new[]{showMediaLabels,showLastOpened,closeAfterLaunch};}}
 void OptionsAction(){if(bulkMode){if(bulkSelection.Count==0)return;if(MessageBox.Show(this,"Delete "+bulkSelection.Count+" selected entries?","Bulk delete",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)DeleteSelected();}else new AboutWindow{Owner=this}.ShowDialog();}
 internal void BeginBulk(){if(!DismissInline())return;optionsButton.ClearValue(Control.TemplateProperty);bulkMode=true;bulkSelection.Clear();optionsButton.Content="Delete selected";System.Windows.Automation.AutomationProperties.SetName(optionsButton,"Delete selected");optionsButton.ToolTip=null;optionsButton.Background=UI.Brush("#B42332");optionsButton.Foreground=UI.Brush("DangerButtonText");undoDelete.Visibility=Visibility.Visible;Refresh();UpdateBulkButton();}
 internal void EndBulk(){bulkMode=false;bulkSelection.Clear();SetOptionsIcon();optionsButton.ClearValue(Control.ForegroundProperty);optionsButton.IsEnabled=true;undoDelete.Visibility=Visibility.Collapsed;Refresh();}
 internal void SelectBulk(string id,bool selected){if(selected)bulkSelection.Add(id);else bulkSelection.Remove(id);UpdateBulkButton();}
 void UpdateBulkButton(){if(bulkMode)optionsButton.IsEnabled=bulkSelection.Count>0;}
 internal void DeleteSelected(){
  var before=data.Entries.ToList();var previous=data.LastDeleted;var previousBatch=data.DeletedBatch;int index=data.LastDeletedIndex;
  var removed=before.Where(e=>bulkSelection.Contains(e.Id)).ToList();if(removed.Count==0)return;
  try{data.DeletedBatch=removed.Select(e=>new RemovedEntry{Entry=e.Clone(),Index=before.IndexOf(e)}).ToList();data.LastDeleted=null;data.LastDeletedIndex=before.IndexOf(removed.Last());data.Entries=before.Where(e=>!bulkSelection.Contains(e.Id)).ToList();if(!preview)Store.Save(data);EndBulk();}
  catch(Exception ex){data.Entries=before;data.LastDeleted=previous;data.DeletedBatch=previousBatch;data.LastDeletedIndex=index;UI.Error(this,"Could not delete entries.\n\n"+ex.Message);}
 }
 internal void CleanCovers(Window owner){try{var unused=CoverCleanup.Unused(data);if(unused.Count==0){MessageBox.Show(owner,"There are no unused covers.","Unused covers");return;}if(MessageBox.Show(owner,"Permanently delete "+unused.Count+" unused cover files? Covers needed by Restore last deleted are kept.","Unused covers",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;int deleted=0;foreach(var file in unused){File.Delete(file);deleted++;}MessageBox.Show(owner,deleted+" unused covers deleted.","Unused covers");}catch(Exception ex){UI.Error(owner,"Could not finish cleaning covers.\n\n"+ex.Message);}}
 bool RestoreBatch(){if(data.DeletedBatch==null||data.DeletedBatch.Count==0)return false;var before=data.Entries.ToList();var batch=data.DeletedBatch;try{foreach(var removed in batch.OrderBy(x=>x.Index)){if(data.Entries.Any(e=>e.Id==removed.Entry.Id))continue;data.Entries.Insert(Math.Min(removed.Index,data.Entries.Count),removed.Entry);}data.DeletedBatch=null;if(!preview)Store.Save(data);ResetFilters();}catch(Exception ex){data.Entries=before;data.DeletedBatch=batch;UI.Error(this,ex.Message);}return true;}
}
public static class OptionsContent {
 static StackPanel Section(Panel root,string title,string key=null){var section=new StackPanel{Tag="SettingsSection:"+(key??title),Margin=new Thickness(0,0,0,16)};var heading=UI.Serif(title,19);heading.Margin=new Thickness(0,4,0,12);section.Children.Add(heading);root.Children.Add(section);return section;}
 static CheckBox AddCheck(Panel root,Window window,string text,Func<MainWindow,bool> get,Action<MainWindow,bool> set){var check=new CheckBox{Content=text,Margin=new Thickness(0,0,0,6)};check.ContentTemplate=(DataTemplate)ThemeColors.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><TextBlock Text='{Binding}' TextWrapping='Wrap'/></DataTemplate>");root.Children.Add(check);bool initializing=false;window.Loaded+=(s,e)=>{initializing=true;var main=window.Owner as MainWindow;if(main!=null)check.IsChecked=get(main);initializing=false;};RoutedEventHandler changed=(s,e)=>{var main=window.Owner as MainWindow;if(main!=null&&!initializing)set(main,check.IsChecked==true);};check.Checked+=changed;check.Unchecked+=changed;return check;}
 static Slider AddFontSlider(Panel root,Window window,string title,Func<MainWindow,double> get,Action<MainWindow,double> set,double minimum=.85,double maximum=1.5){var label=UI.Label(title+" · 100%",13,UI.Text);root.Children.Add(label);var slider=new Slider{Minimum=minimum,Maximum=maximum,Value=1,TickFrequency=.05,IsSnapToTickEnabled=true,Width=260,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(5,10,0,18)};System.Windows.Automation.AutomationProperties.SetName(slider,title);root.Children.Add(slider);bool initializing=false;window.Loaded+=(s,e)=>{initializing=true;var main=window.Owner as MainWindow;if(main!=null)slider.Value=get(main);initializing=false;label.Text=title+" · "+Math.Round(slider.Value*100)+"%";};slider.ValueChanged+=(s,e)=>{label.Text=title+" · "+Math.Round(slider.Value*100)+"%";var main=window.Owner as MainWindow;if(main!=null&&!initializing)set(main,slider.Value);};return slider;}
 static void AddPixelSlider(Panel root,Window window,string title,Func<MainWindow,double> get,Action<MainWindow,double> set,double maximum,double step){var label=UI.Label(title,13,UI.Text);root.Children.Add(label);var slider=new Slider{Minimum=0,Maximum=maximum,TickFrequency=step,IsSnapToTickEnabled=true,Width=260,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(5,10,0,18)};System.Windows.Automation.AutomationProperties.SetName(slider,title);root.Children.Add(slider);bool initializing=false;Action update=()=>label.Text=title+" · "+slider.Value.ToString("0.#")+" px";window.Loaded+=(s,e)=>{initializing=true;var main=window.Owner as MainWindow;if(main!=null)slider.Value=get(main);initializing=false;update();};slider.ValueChanged+=(s,e)=>{update();var main=window.Owner as MainWindow;if(main!=null&&!initializing)set(main,slider.Value);};}
 static void AddLabelPosition(Panel root,Window window,string label,bool includeBelowTitle,Func<MainWindow,CoverLabelPosition> get,Action<MainWindow,CoverLabelPosition> set){
  var names=new[]{"Below title","Top left","Top right","Bottom left","Bottom right"};
  int first=includeBelowTitle?0:1;
  root.Children.Add(UI.Label(label,13,UI.Text));
  var picker=UI.Combo(names.Skip(first),names[first]);picker.Width=180;picker.HorizontalAlignment=HorizontalAlignment.Left;picker.Margin=new Thickness(0,6,0,12);
  System.Windows.Automation.AutomationProperties.SetName(picker,label);
  root.Children.Add(picker);
  bool initializing=false;
  window.Loaded+=(s,e)=>{var main=window.Owner as MainWindow;if(main==null)return;initializing=true;picker.SelectedIndex=(int)get(main)-first;initializing=false;};
  picker.SelectionChanged+=(s,e)=>{var main=window.Owner as MainWindow;if(main!=null&&!initializing&&picker.SelectedIndex>=0)set(main,(CoverLabelPosition)(picker.SelectedIndex+first));};
 }
 public static void Build(Window window){UI.ConfigureWindow(window);window.Title="Options";window.Width=570;window.Height=650;window.MinWidth=430;window.MinHeight=380;window.WindowStartupLocation=WindowStartupLocation.CenterOwner;
  var frame=new DockPanel{Margin=new Thickness(18)};window.Content=frame;
  var close=UI.Button("Close",()=>window.Close());close.Margin=new Thickness(0,12,0,0);close.HorizontalAlignment=HorizontalAlignment.Right;DockPanel.SetDock(close,Dock.Bottom);frame.Children.Add(close);
  var tabs=new TabControl{Background=UI.Paper,BorderBrush=UI.Line,Foreground=UI.Text};frame.Children.Add(tabs);
  tabs.ItemContainerStyle=(Style)ThemeColors.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='TabItem'><Setter Property='Foreground' Value='#9DA8BF'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TabItem'><Border x:Name='tab' Background='Transparent' Padding='18,10' BorderBrush='Transparent' BorderThickness='0,0,0,2'><ContentPresenter ContentSource='Header'/></Border><ControlTemplate.Triggers><Trigger Property='IsSelected' Value='True'><Setter Property='Foreground' Value='#BBDDEB'/><Setter TargetName='tab' Property='BorderBrush' Value='#BBDDEB'/><Setter TargetName='tab' Property='Background' Value='#1C2130'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='tab' Property='BorderBrush' Value='#EDF0F8'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
  var root=new StackPanel{Margin=new Thickness(14)};
  tabs.Items.Add(new TabItem{Header="Settings",Content=new ScrollViewer{Content=root,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
  var coverRoot=new StackPanel{Margin=new Thickness(14)};var listRoot=new StackPanel{Margin=new Thickness(14)};
  tabs.Items.Add(new TabItem{Header="Cover view",Content=new ScrollViewer{Content=coverRoot,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
  tabs.Items.Add(new TabItem{Header="List view",Content=new ScrollViewer{Content=listRoot,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
  tabs.Items.Add(new TabItem{Header="Colors",Content=ColorsContent.Build(window)});
  tabs.Items.Add(new TabItem{Header="Font",Content=FontsContent.Build(window)});
  var general=Section(root,"General");var checks=new StackPanel();general.Children.Add(checks);
  AddCheck(general,window,"Edit entries in a right-side panel",main=>main.InlineEditor,(main,value)=>main.InlineEditor=value);
  var hideSearch=AddCheck(general,window,"Hide search box",main=>main.HideSearchBox,(main,value)=>main.HideSearchBox=value);hideSearch.ToolTip="Hiding the search box clears the current title search. Ctrl+F shows it again.";
  AddCheck(general,window,"Hide group separators",main=>main.HideGroupSeparators,(main,value)=>main.HideGroupSeparators=value);
  AddCheck(general,window,"Use media/status colors for group separators",main=>main.ColoredGroupSeparators,(main,value)=>main.ColoredGroupSeparators=value);
  var coloredNames=AddCheck(general,window,"Use media/status colors for group names",main=>main.ColoredGroupNames,(main,value)=>main.ColoredGroupNames=value);
  var labelStyle=AddCheck(general,window,"Label style",main=>main.GroupLabelStyle,(main,value)=>main.GroupLabelStyle=value);labelStyle.Margin=new Thickness(24,0,0,6);labelStyle.SetBinding(UIElement.VisibilityProperty,new System.Windows.Data.Binding("IsChecked"){Source=coloredNames,Converter=new BooleanToVisibilityConverter()});
  var coverActions=Section(coverRoot,"Entry actions","Covers/Actions");
  AddCheck(coverActions,window,"Click cover to launch and title to edit",main=>main.LaunchFromCover,(main,value)=>main.LaunchFromCover=value);
  var covers=Section(coverRoot,"Card layout","Covers/Layout");
  AddCheck(covers,window,"Share rows between groups",main=>main.ShareGroupRows,(main,value)=>main.ShareGroupRows=value);
  AddPixelSlider(covers,window,"Horizontal entry spacing",main=>main.CoverHorizontalSpacing,(main,value)=>main.CoverHorizontalSpacing=value,64,1);
  AddPixelSlider(covers,window,"Vertical entry spacing",main=>main.CoverVerticalSpacing,(main,value)=>main.CoverVerticalSpacing=value,64,1);
  AddPixelSlider(covers,window,"Entry border width",main=>main.CoverBorderWidth,(main,value)=>main.CoverBorderWidth=value,6,.5);
  AddFontSlider(covers,window,"Card background opacity",main=>main.CoverBackgroundOpacity,(main,value)=>main.CoverBackgroundOpacity=value,0,1);
  var coverInfo=Section(coverRoot,"Visible information","Covers/Information");
  var coverChecks=new WrapPanel{ItemWidth=165};coverInfo.Children.Add(coverChecks);
  foreach(CoverDetailFields field in Enum.GetValues(typeof(CoverDetailFields))){
   if(field==CoverDetailFields.None||field==CoverDetailFields.All)continue;
   AddCheck(coverChecks,window,"Show "+field.ToString().ToLowerInvariant(),main=>main.CoverDetailVisible(field),(main,value)=>main.SetCoverDetailVisible(field,value));
  }
  var coverLabels=Section(coverRoot,"Label placement","Covers/Labels");
  AddLabelPosition(coverLabels,window,"Media label position",false,main=>main.CoverMediaPosition,(main,value)=>main.CoverMediaPosition=value);
  AddLabelPosition(coverLabels,window,"Status label position",true,main=>main.CoverStatusPosition,(main,value)=>main.CoverStatusPosition=value);
  var coverText=Section(coverRoot,"Text","Covers/Text");
  AddCheck(coverText,window,"Two-line titles",main=>main.TwoLineCoverTitles,(main,value)=>main.TwoLineCoverTitles=value);
  AddFontSlider(coverText,window,"Covers font size",main=>main.CoverFontScale,(main,value)=>main.CoverFontScale=value);
  AddFontSlider(coverText,window,"Covers group name size",main=>main.CoverGroupFontScale,(main,value)=>main.CoverGroupFontScale=value,.5,2);

  var listActions=Section(listRoot,"Entry actions","List/Actions");
  AddCheck(listActions,window,"Click cover to launch (also hides Open button)",main=>main.LaunchFromListCover,(main,value)=>main.LaunchFromListCover=value);
  var listLayout=Section(listRoot,"Row layout","List/Layout");
  var listCovers=AddFontSlider(listLayout,window,"List cover size",main=>main.ListCoverScale,(main,value)=>main.ListCoverScale=value,.5,1.5);
  AddPixelSlider(listLayout,window,"Vertical entry spacing",main=>main.ListVerticalSpacing,(main,value)=>main.ListVerticalSpacing=value,64,1);
  AddCheck(listLayout,window,"Hide separators",main=>main.HideListSeparators,(main,value)=>main.HideListSeparators=value);
  AddFontSlider(listLayout,window,"Group background opacity",main=>main.ListGroupOpacity,(main,value)=>main.ListGroupOpacity=value,0,1);
  var list=Section(listRoot,"Labels","List/Labels");
  AddCheck(list,window,"Use media colors for media names",main=>main.ColoredListMedia,(main,value)=>main.ColoredListMedia=value);
  var listLabels=AddCheck(list,window,"Use label style",main=>main.ListLabelStyle,(main,value)=>main.ListLabelStyle=value);
  var labelOptions=new StackPanel{Margin=new Thickness(24,0,0,6)};
  list.Children.Add(labelOptions);
  labelOptions.SetBinding(UIElement.VisibilityProperty,new System.Windows.Data.Binding("IsChecked"){Source=listLabels,Converter=new BooleanToVisibilityConverter()});
  var labelFields=new WrapPanel{ItemWidth=126,Margin=new Thickness(0,0,0,10)};
  labelOptions.Children.Add(labelFields);
  foreach(ListLabelFields field in Enum.GetValues(typeof(ListLabelFields))){
   if(field==ListLabelFields.None||field==ListLabelFields.All)continue;
   string caption=field==ListLabelFields.LastOpened?"Last opened":field.ToString();
   AddCheck(labelFields,window,caption,main=>main.ListLabelEnabled(field),(main,value)=>main.SetListLabelEnabled(field,value));
  }
  AddFontSlider(labelOptions,window,"Label background opacity",main=>main.ListLabelOpacity,(main,value)=>main.ListLabelOpacity=value,0,1);
  AddFontSlider(labelOptions,window,"Label background size",main=>main.ListLabelSize,(main,value)=>main.ListLabelSize=value,.5,2);
  var listText=Section(listRoot,"Text","List/Text");
  AddFontSlider(listText,window,"List font size",main=>main.ListFontScale,(main,value)=>main.ListFontScale=value);
  AddFontSlider(listText,window,"List group name size",main=>main.ListGroupFontScale,(main,value)=>main.ListGroupFontScale=value,.5,2);
  var oldMargins=new Dictionary<CheckBox,Thickness>();window.Loaded+=(s,e)=>{var main=window.Owner as MainWindow;if(main!=null){foreach(var check in main.OptionChecks){oldMargins[check]=check.Margin;check.Margin=new Thickness(0,0,0,6);(Convert.ToString(check.Content)=="Show media labels"?(Panel)coverChecks:checks).Children.Add(check);}main.TrackSizeSlider(listCovers);}WindowBounds.KeepDialogVisible(window);};window.Closed+=(s,e)=>{foreach(var pair in oldMargins){((Panel)pair.Key.Parent).Children.Remove(pair.Key);pair.Key.Margin=pair.Value;}oldMargins.Clear();};
  BackgroundContent.Build(Section(root,"Custom background"),window);
  var librarySection=Section(root,"Library");
  var restore=UI.Button("Restore last deleted",()=>{var main=window.Owner as MainWindow;if(main!=null)main.UndoDelete();});restore.HorizontalAlignment=HorizontalAlignment.Left;restore.Margin=new Thickness(0,0,0,12);librarySection.Children.Add(restore);window.Loaded+=(s,e)=>{var main=window.Owner as MainWindow;restore.IsEnabled=main!=null&&main.CanRestore;};restore.Click+=(s,e)=>{var main=window.Owner as MainWindow;restore.IsEnabled=main!=null&&main.CanRestore;};
  var library=new WrapPanel();library.Children.Add(UI.Button("Export library…",()=>{var main=window.Owner as MainWindow;if(main!=null)main.ExportLibrary(window);}));library.Children.Add(UI.Button("Import library…",()=>{var main=window.Owner as MainWindow;if(main!=null)main.ImportLibrary(window);}));librarySection.Children.Add(library);
  var cleanup=UI.DangerButton("Delete unused covers",()=>{var main=window.Owner as MainWindow;if(main!=null)main.CleanCovers(window);});cleanup.Padding=new Thickness(12,6,12,6);cleanup.HorizontalAlignment=HorizontalAlignment.Left;cleanup.Margin=new Thickness(0,14,0,8);librarySection.Children.Add(cleanup);
  var bulk=UI.DangerButton("Bulk delete",()=>{var main=window.Owner as MainWindow;window.Close();if(main!=null)main.BeginBulk();});bulk.Padding=new Thickness(12,6,12,6);bulk.HorizontalAlignment=HorizontalAlignment.Left;librarySection.Children.Add(bulk);

 }
}
}
