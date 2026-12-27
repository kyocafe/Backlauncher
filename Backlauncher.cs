using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Serialization;
using System.Windows.Shell;
using System.Windows.Data;

[assembly:System.Reflection.AssemblyTitle("Backlauncher")]
[assembly:System.Reflection.AssemblyProduct("Backlauncher")]
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.0.0.0")]
namespace BacklauncherApp {
public class Entry {
 public string Id { get; set; }
 public string Title { get; set; }
 public string Media { get; set; }
 public string Status { get; set; }
 public string Cover { get; set; }
 public double CoverZoom { get; set; }
 public double CoverX { get; set; }
 public double CoverY { get; set; }
 public int Progress { get; set; }
 public int Total { get; set; }
 public DateTime? Start { get; set; }
 public DateTime? End { get; set; }
 public double? Score { get; set; }
 public string Notes { get; set; }
 public string TargetType { get; set; }
 public List<string> PlaylistFiles { get; set; }
 public string PlaylistPlayer { get; set; }
 public string Target { get; set; }
 public string Arguments { get; set; } public string RetroCore{get;set;}public string RetroGame{get;set;}
 public string WorkingDirectory { get; set; }
 public DateTime? LastOpened { get; set; }
 public DateTime Created { get; set; }
 public Entry() { Id = Guid.NewGuid().ToString("N"); Title=""; Media="Anime"; Status="Planned"; TargetType="Web link"; Created=DateTime.UtcNow; CoverZoom=1; CoverX=CoverY=.5; }
 public Entry Clone() {var copy=(Entry)MemberwiseClone();if(PlaylistFiles!=null)copy.PlaylistFiles=new List<string>(PlaylistFiles);return copy;}
}
public class RemovedEntry {public Entry Entry{get;set;}public int Index{get;set;}}
public class Library {public List<RemovedEntry> DeletedBatch{get;set;} public Entry LastDeleted{get;set;}public int LastDeletedIndex{get;set;} public List<Entry> Entries { get; set; } public string ViewMode { get; set; } public Library() { Entries = new List<Entry>(); ViewMode="Covers"; } }
public class ViewSettings { public bool? InlineEditor{get;set;}public bool? HideSearchBox{get;set;}public bool? ListInlineEditor{get;set;}public bool? CoverInlineEditor{get;set;}public bool? LaunchFromListCover{get;set;}public double? ListGroupOpacity{get;set;}
 public BackgroundSettings CustomBackground{get;set;}
 public List<ColorSetting> Colors{get;set;}public string TitleFontFamily{get;set;}public string InterfaceFontFamily{get;set;}
 public List<ColumnSetting> Columns{get;set;}
  public bool LaunchFromCover{get;set;}public CoverDetailFields? CoverDetails{get;set;}public CoverLabelPosition CoverMediaPosition{get;set;}public CoverLabelPosition CoverStatusPosition{get;set;}public double? CoverVerticalSpacing{get;set;}public double? CoverBackgroundOpacity{get;set;}
  public bool ListLabelStyle{get;set;}public ListLabelFields? ListLabelFields{get;set;}public double ListVerticalSpacing{get;set;}public double? ListLabelOpacity{get;set;}public double? ListLabelSize{get;set;}
  public bool? ColoredListMedia{get;set;}public bool? HideGroupSeparators{get;set;}public bool? ColoredGroupSeparators{get;set;}public double? CoverBorderWidth{get;set;}public double? CoverHorizontalSpacing{get;set;}public double CoverGroupFontScale{get;set;}public double ListGroupFontScale{get;set;}public bool? GroupLabelStyle{get;set;}public bool? HideListSeparators{get;set;}public bool? ColoredGroupNames{get;set;}public bool? TwoLineCoverTitles{get;set;}public double ListCoverScale{get;set;}public bool? ShareGroupRows{get;set;}public double FontScale{get;set;}public double ListFontScale{get;set;}public double CoverFontScale{get;set;}public bool? CloseAfterLaunch{get;set;}public bool? ShowMediaLabels{get;set;}public bool? ShowLastOpened{get;set;}public double CoverScale{get;set;}public double ListScale{get;set;}public string RetroArchPath{get;set;}public string RetroLastCore{get;set;}
 public string ViewMode{get;set;}public string Sort{get;set;}public bool SortReversed{get;set;}public string GroupBy{get;set;}public string Search{get;set;}
 [XmlArray(IsNullable=true)] public List<string> Media{get;set;}[XmlArray(IsNullable=true)] public List<string> States{get;set;}
 public double Width{get;set;}public double Height{get;set;}public double Left{get;set;}public double Top{get;set;}public bool HasBounds{get;set;}public bool Maximized{get;set;}
}
public static class OptionsStore {
 public static string FileName{get{return Path.Combine(Store.Root,"preferencias.xml");}}
 public static ViewSettings Load(){try{if(File.Exists(FileName))using(var stream=File.OpenRead(FileName)){
  var xml=System.Xml.Linq.XDocument.Load(stream);ViewSettings settings;using(var reader=xml.CreateReader())settings=(ViewSettings)new XmlSerializer(typeof(ViewSettings)).Deserialize(reader);
  System.Xml.Linq.XNamespace xsi="http://www.w3.org/2001/XMLSchema-instance";
  var media=xml.Root.Element("Media");var states=xml.Root.Element("States");
  if(media==null||(bool?)media.Attribute(xsi+"nil")==true)settings.Media=null;
  if(states==null||(bool?)states.Attribute(xsi+"nil")==true)settings.States=null;
  return settings;
 }}catch{}return new ViewSettings();}
 public static void Save(ViewSettings options){Directory.CreateDirectory(Store.Root);string temp=FileName+".tmp";using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){new XmlSerializer(typeof(ViewSettings)).Serialize(stream,options);stream.Flush(true);}if(File.Exists(FileName))File.Replace(temp,FileName,FileName+".bak");else File.Move(temp,FileName);}
}
public static class Store {
 public static readonly string DefaultRoot=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data");
 public static string Root=DefaultRoot;
 public static string CoversRoot{get{return Path.Combine(Root==DefaultRoot?AppDomain.CurrentDomain.BaseDirectory:Root,"covers");}}
 public static string ResolveCover(string path){if(string.IsNullOrWhiteSpace(path)||Path.IsPathRooted(path))return path;string relative=path.Replace('/',Path.DirectorySeparatorChar);if(relative.StartsWith("covers"+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)){string full=Path.GetFullPath(Path.Combine(CoversRoot,relative.Substring(7)));if(!full.StartsWith(Path.GetFullPath(CoversRoot)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("Invalid cover path.");return full;}return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,path));}
 public static string FileName { get { return Path.Combine(Root,"biblioteca.xml"); } }
 public static Library Read(string path){using(var stream=File.OpenRead(path))return (Library)new XmlSerializer(typeof(Library)).Deserialize(stream);}
 public static Library Load() { return File.Exists(FileName) ? Read(FileName) : new Library(); }
 public static void Save(Library data) {
  Directory.CreateDirectory(Root);
  string tmp = FileName+".tmp";
  using(var f=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)) { new XmlSerializer(typeof(Library)).Serialize(f,data); f.Flush(true); }
  if(File.Exists(FileName)) File.Replace(tmp,FileName,FileName+".bak"); else File.Move(tmp,FileName);
 }
 public static string ImportCover(string path) {
  if(string.IsNullOrWhiteSpace(path)) return null;
  string full=Path.GetFullPath(ResolveCover(path));
  string folder=CoversRoot;
  if(full.StartsWith(folder+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)) return Path.Combine("covers",Path.GetFileName(full));
  Directory.CreateDirectory(folder);
  string dest=Path.Combine(folder,Guid.NewGuid().ToString("N")+Path.GetExtension(full));
  File.Copy(full,dest); return Path.Combine("covers",Path.GetFileName(dest));
 }
}
public static class Logic {
 public static readonly string[] Media={"Anime","TV series","Manga","Movie","Game","Visual novel","Book","Other"};
 public static readonly string[] States={"In progress","Completed","On hold","Dropped","Planned","Up to date"};
 public static string Unit(string media) { return (media=="Book") ? "Volumes" : (media=="Anime" || media=="TV series" || media=="Manga") ? "Chapters" : "Progress"; }
 public static bool HasProgress(string media) { return HasQuickProgress(media); }
 public static bool HasQuickProgress(string media){return media=="Anime"||media=="TV series"||media=="Manga"||media=="Book";}
 public static bool ShowQuickProgress(Entry entry){return HasQuickProgress(entry.Media)&&entry.Status!="Planned"&&entry.Status!="Completed"&&entry.Status!="Dropped";}
 public static bool CanAdjustProgress(Entry entry,int delta){long value=(long)entry.Progress+delta;return HasQuickProgress(entry.Media)&&value>=0&&value<=int.MaxValue&&(entry.Total==0||value<=entry.Total);}
 public static string ProgressText(Entry e) { return HasProgress(e.Media)?Unit(e.Media)+"  "+e.Progress+(e.Total>0?" / "+e.Total:""):""; }
 public static string Validate(Entry e) {
  if(string.IsNullOrWhiteSpace(e.Title)) return "Enter a title for this entry.";
  if(HasProgress(e.Media) && (e.Progress<0 || e.Total<0 || (e.Total>0 && e.Progress>e.Total))) return "Progress must be zero or greater and cannot exceed the total.";
  if(e.Score.HasValue && (double.IsNaN(e.Score.Value) || double.IsInfinity(e.Score.Value) || e.Score<0 || e.Score>10)) return "Score must be between 0 and 10.";
  if(e.Media!="Movie" && e.Start.HasValue && e.End.HasValue && e.End<e.Start) return "The end date cannot be earlier than the start date.";
  if(!string.IsNullOrWhiteSpace(e.Target) && e.TargetType=="Web link") { Uri u; if(!Uri.TryCreate(e.Target,UriKind.Absolute,out u) || (u.Scheme!="http" && u.Scheme!="https") || string.IsNullOrEmpty(u.Host)) return "The link must start with https:// or http:// and have a valid domain."; }
  if(e.TargetType=="Steam"&&!string.IsNullOrWhiteSpace(e.Target)&&!SteamIds.ValidId(e.Target))return "Enter a valid numeric Steam App ID.";
  return null;
 }
 public static ProcessStartInfo LaunchInfo(Entry e) {
  if(e.TargetType=="Playlist"){string validation=Validate(e);if(validation!=null)throw new InvalidOperationException(validation);return PlaylistLaunch.Create(e);}
  if(string.IsNullOrWhiteSpace(e.Target)) throw new InvalidOperationException("This entry has no launch target yet. Use Edit to assign a link, program or file.");
  string error=Validate(e); if(error!=null) throw new InvalidOperationException(error);
  if(e.TargetType=="Steam")return new ProcessStartInfo("steam://rungameid/"+uint.Parse(e.Target,CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)){UseShellExecute=true};
  if(e.TargetType=="Web link") return new ProcessStartInfo(e.Target) { UseShellExecute=true };
  string exe=Environment.ExpandEnvironmentVariables(e.Target.Trim().Trim('"'));
  if(!Path.IsPathRooted(exe)||!File.Exists(exe))throw new InvalidOperationException("Select the full path to an existing program or file.");
  if(e.TargetType=="RetroArch"&&!string.Equals(Path.GetExtension(exe),".exe",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Select the RetroArch executable (.exe).");
  string dir=string.IsNullOrWhiteSpace(e.WorkingDirectory) ? Path.GetDirectoryName(exe) : Environment.ExpandEnvironmentVariables(e.WorkingDirectory);
  if(!Directory.Exists(dir)) throw new InvalidOperationException("The working directory does not exist.");
  string arguments=e.Arguments??"";
  if(e.TargetType=="RetroArch"){
   string core=Environment.ExpandEnvironmentVariables(e.RetroCore??""),game=Environment.ExpandEnvironmentVariables(e.RetroGame??"");
   if(!Path.IsPathRooted(core)||!File.Exists(core)||!string.Equals(Path.GetExtension(core),".dll",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Select an installed RetroArch core (.dll).");
   if(!Path.IsPathRooted(game)||!File.Exists(game))throw new InvalidOperationException("Select an existing game file.");
   arguments="-L "+QuotePath(core)+" "+QuotePath(game);dir=Path.GetDirectoryName(exe);
  }
  return new ProcessStartInfo(exe,arguments) { UseShellExecute=true, WorkingDirectory=dir };
 }
 public static string QuotePath(string path){if(path.IndexOf('"')>=0||path.IndexOf('\r')>=0||path.IndexOf('\n')>=0)throw new InvalidOperationException("Invalid path.");return "\""+path+"\"";}
 public static IEnumerable<Entry> Query(IEnumerable<Entry> source,string search,string media,string state,string sort) {
  return Query(source,search,media=="All media"?Media:new[]{media},state=="All statuses"?States:new[]{state},sort);
 }
 public static IEnumerable<Entry> Query(IEnumerable<Entry> source,string search,IEnumerable<string> media,IEnumerable<string> states,string sort,bool reversed=false) {
  var selectedMedia=new HashSet<string>(media);var selectedStates=new HashSet<string>(states);
  var q=source.Where(e=>(string.IsNullOrEmpty(search)||(e.Title??"").IndexOf(search,StringComparison.CurrentCultureIgnoreCase)>=0)&&selectedMedia.Contains(e.Media)&&selectedStates.Contains(e.Status));
  switch(sort){
   case "Last opened":return Dates(q,e=>e.LastOpened,!reversed);
   case "Start date":return Dates(q,e=>e.Media=="Movie"?null:e.Start,reversed);
   case "End date":return Dates(q,e=>e.End,reversed);
   case "Media":return Ordered(q,e=>e.Media,reversed).ThenBy(e=>e.Title);
   case "Status":return Ordered(q,e=>Array.IndexOf(States,e.Status),reversed).ThenBy(e=>e.Title);
   case "Score":var rated=q.OrderBy(e=>!e.Score.HasValue);return (!reversed?rated.ThenByDescending(e=>e.Score):rated.ThenBy(e=>e.Score)).ThenBy(e=>e.Title);
   case "Progress":var tracked=q.OrderBy(e=>!HasProgress(e.Media));return (!reversed?tracked.ThenByDescending(e=>e.Progress):tracked.ThenBy(e=>e.Progress)).ThenBy(e=>e.Title);
   case "Recently added":return Ordered(q,e=>e.Created,!reversed).ThenBy(e=>e.Title);
   default:return reversed?q.OrderByDescending(e=>e.Title,StringComparer.CurrentCultureIgnoreCase):q.OrderBy(e=>e.Title,StringComparer.CurrentCultureIgnoreCase);
  }
 }
 static IOrderedEnumerable<Entry> Ordered<T>(IEnumerable<Entry> source,Func<Entry,T> key,bool descending){return descending?source.OrderByDescending(key):source.OrderBy(key);}
 static IEnumerable<Entry> Dates(IEnumerable<Entry> source,Func<Entry,DateTime?> key,bool descending){var known=source.OrderBy(e=>!key(e).HasValue);return (descending?known.ThenByDescending(key):known.ThenBy(key)).ThenBy(e=>e.Title);}
}
public static class NativeChrome {
 public static void Attach(Window window){window.WindowStyle=WindowStyle.None;WindowChrome.SetWindowChrome(window,new WindowChrome{CaptionHeight=34,ResizeBorderThickness=new Thickness(5),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false});window.SourceInitialized+=(s,e)=>{WindowBounds.Attach(window);Apply(window);};}
 public static void Apply(Window window) {
  if(window==null||window.Content is Grid&&((Grid)window.Content).Name=="WindowFrame")return;
  object content=window.Content;window.Content=null;var frame=new Grid{Name="WindowFrame"};frame.RowDefinitions.Add(new RowDefinition{Height=new GridLength(34)});frame.RowDefinitions.Add(new RowDefinition());
  var caption=new Border{Background=UI.Brush("#000000")};var bar=new DockPanel{LastChildFill=true};caption.Child=bar;
  var controls=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(controls,Dock.Right);bar.Children.Add(controls);
  controls.Children.Add(CaptionButton("Minimize","M 0,5 L 10,5",()=>SystemCommands.MinimizeWindow(window),false));
  var maximize=CaptionButton("Maximize","M 0,0 L 10,0 10,10 0,10 Z",()=>{if(window.WindowState==WindowState.Maximized)SystemCommands.RestoreWindow(window);else SystemCommands.MaximizeWindow(window);},false);controls.Children.Add(maximize);
  window.StateChanged+=(s,e)=>{bool restored=window.WindowState==WindowState.Maximized;maximize.ToolTip=restored?"Restore":"Maximize";System.Windows.Automation.AutomationProperties.SetName(maximize,Convert.ToString(maximize.ToolTip));((System.Windows.Shapes.Path)maximize.Content).Data=Geometry.Parse(restored?"M 0,3 L 7,3 7,10 0,10 Z M 3,3 L 3,0 10,0 10,7 7,7":"M 0,0 L 10,0 10,10 0,10 Z");};
  if(window.WindowState==WindowState.Maximized){maximize.ToolTip="Restore";System.Windows.Automation.AutomationProperties.SetName(maximize,"Restore");((System.Windows.Shapes.Path)maximize.Content).Data=Geometry.Parse("M 0,3 L 7,3 7,10 0,10 Z M 3,3 L 3,0 10,0 10,7 7,7");}
  controls.Children.Add(CaptionButton("Close","M 0,0 L 10,10 M 0,10 L 10,0",()=>window.Close(),true));
  var appIcon=new Image{Source=window.Icon,Width=20,Height=20,Margin=new Thickness(10,0,0,0),VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};DockPanel.SetDock(appIcon,Dock.Left);bar.Children.Add(appIcon);
  var title=UI.Label(window.Title,12,UI.Muted);title.TextWrapping=TextWrapping.NoWrap;title.TextTrimming=TextTrimming.CharacterEllipsis;title.VerticalAlignment=VerticalAlignment.Center;title.Margin=new Thickness(12,0,0,0);title.IsHitTestVisible=false;bar.Children.Add(title);frame.Children.Add(caption);
  var host=new ContentPresenter{Content=content};Grid.SetRow(host,1);frame.Children.Add(host);window.Content=frame;
 }
 static Button CaptionButton(string label,string geometry,Action action,bool close){var b=new Button{Width=46,Height=34,Background=UI.Brush("#000000"),Foreground=Brushes.White,BorderThickness=new Thickness(0),Padding=new Thickness(0),ToolTip=label,Cursor=Cursors.Hand};b.Content=new System.Windows.Shapes.Path{Data=Geometry.Parse(geometry),Width=10,Height=10,Stroke=Brushes.White,StrokeThickness=1,Stretch=Stretch.Uniform};b.Template=(ControlTemplate)ThemeColors.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'><Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='Transparent' BorderThickness='1'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='"+(close?"#C42B1C":"#292D35")+"'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#BBDDEB'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");b.Click+=(s,e)=>action();WindowChrome.SetIsHitTestVisibleInChrome(b,true);System.Windows.Automation.AutomationProperties.SetName(b,label);return b;}
}
public static class UI {
 public const string StarGlyph="M 8,0 L 10,5 16,6 12,10 13,16 8,13 3,16 4,10 0,6 6,5 Z";
 public static FrameworkElement ScoreDisplay(double value,double size){var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};var star=Icon(StarGlyph,size,true,Accent);star.Margin=new Thickness(0,0,4,0);row.Children.Add(star);row.Children.Add(Label(value.ToString("0.#"),size,Muted));return row;}
 public const string NotesGlyph="M 2,1 L 10,1 14,5 14,17 2,17 Z M 10,1 L 10,5 14,5 M 5,8 L 11,8 M 5,11 L 11,11 M 5,14 L 9,14";
 public static Border NotesIndicator(string notes){
  var icon=new Border{Padding=new Thickness(3),Background=Brushes.Transparent,Focusable=true,Child=Icon(NotesGlyph,14,false,Muted),VerticalAlignment=VerticalAlignment.Center};
  icon.ToolTip=new TextBlock{Text=notes,TextWrapping=TextWrapping.Wrap,MaxWidth=380,Foreground=Text};
  ToolTipService.SetInitialShowDelay(icon,300);ToolTipService.SetShowDuration(icon,60000);System.Windows.Automation.AutomationProperties.SetName(icon,"Notes");return icon;
 }
 public static System.Windows.Shapes.Path Icon(string geometry,double size,bool filled,Brush color){return new System.Windows.Shapes.Path{Data=Geometry.Parse(geometry),Width=size,Height=size,Stretch=Stretch.Uniform,Stroke=filled?null:color,Fill=filled?color:null,StrokeThickness=1.4,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,VerticalAlignment=VerticalAlignment.Center};}
 public static FrameworkElement DropDownLabel(string text){var panel=new DockPanel{LastChildFill=true};var arrow=Icon("M 0,0 L 4,4 8,0",8,false,Accent);arrow.Height=5;arrow.Margin=new Thickness(12,0,0,0);DockPanel.SetDock(arrow,Dock.Right);panel.Children.Add(arrow);panel.Children.Add(Label(text,14,Brush("FilterText")));return panel;}
 public static Button DangerButton(string text,Action action){var button=Button(text,action);button.Background=Brush("#B42332");button.Foreground=Brush("DangerButtonText");return button;}
 public static Brush MediaColor(string medium){switch(medium){case "Anime":return Brush("#914B53");case "TV series":return Brush("#315F86");case "Manga":return Brush("#386B7A");case "Movie":return Brush("#654B8A");case "Game":return Brush("#246956");case "Visual novel":return Brush("#A25F2D");case "Book":return Brush("#88712C");default:return Brush("#53606C");}}
 public static void FitContentHeight(Window window){window.SourceInitialized+=(s,e)=>FitHeightNow(window);window.Loaded+=(s,e)=>{FitHeightNow(window);WindowBounds.KeepDialogVisible(window);};window.ContentRendered+=(s,e)=>WindowBounds.KeepDialogVisible(window);}
 public static void FitHeightNow(Window window){var content=window.Content as FrameworkElement;if(content==null)return;double limit=Math.Max(300,WindowBounds.AvailableHeight(window)-16);window.MaxHeight=limit;window.MinHeight=Math.Min(window.MinHeight,limit);content.Measure(new Size(window.Width,double.PositiveInfinity));window.Height=Math.Min(limit,Math.Max(window.MinHeight,Math.Ceiling(content.DesiredSize.Height)));}
 public static void CalendarField(DatePicker picker){picker.Loaded+=(s,e)=>{picker.ApplyTemplate();var button=picker.Template.FindName("PART_Button",picker) as FrameworkElement;if(button!=null)button.Visibility=Visibility.Collapsed;var text=picker.Template.FindName("PART_TextBox",picker) as DatePickerTextBox;if(text!=null){text.PreviewMouseLeftButtonUp-=OpenCalendar;text.PreviewMouseLeftButtonUp+=OpenCalendar;}};}
 static void OpenCalendar(object sender,MouseButtonEventArgs e){var text=(DatePickerTextBox)sender;var picker=text.TemplatedParent as DatePicker;if(picker==null)return;e.Handled=true;if(text.IsMouseCaptured)text.ReleaseMouseCapture();text.Focus();picker.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,new Action(()=>{if(picker.IsLoaded&&picker.IsEnabled)picker.IsDropDownOpen=true;}));}
 public static void ConfigureWindow(Window window){window.Style=(Style)Application.Current.FindResource(typeof(Window));using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Backlauncher.Icon")){window.Icon=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);}NativeChrome.Attach(window);}
 static readonly Dictionary<string,Brush> brushes=new Dictionary<string,Brush>();
 public static Brush Brush(string s) {var themed=ThemeColors.Find(s);if(themed!=null)return themed;lock(brushes){Brush brush;if(brushes.TryGetValue(s,out brush))return brush;brush=(Brush)new BrushConverter().ConvertFromString(s);brush.Freeze();if(brushes.Count<64)brushes[s]=brush;return brush;}}
 public static readonly Brush Text=Brush("#EDF0F8"), Muted=Brush("#9DA8BF"), Accent=Brush("#BBDDEB"), BlueInk=Brush("#BBDDEB"), Paper=Brush("#1C2130"), Line=Brush("#353E50"), GroupLine=Brush("#465267"), FilterButton=Brush("#2A3547"), ButtonText=Brush("ButtonText"), AccentButtonText=Brush("AccentButtonText");
 public static TextBlock Serif(string text,double size) { var t=Label(text,size,Text); t.SetResourceReference(TextBlock.FontFamilyProperty,"TitleFont"); return t; }
 public static Brush StatusColor(string status) {switch(status){case "Dropped":return Brush("#D99399");case "In progress":return Brush("#86BCE8");case "Completed":return Brush("#91CDB8");case "On hold":return Brush("#D8C58D");case "Up to date":return Brush("#BEA9DA");default:return Brush("#A5AAB5");}}
 public static TextBlock Label(string text,double size,Brush color) { return new TextBlock { Text=text, FontSize=size, Foreground=color, TextWrapping=TextWrapping.Wrap }; }
 public static Button Button(string text,Action action,bool primary=false) { var b=new Button { Content=text, Padding=new Thickness(15,10,15,10), Margin=new Thickness(0,0,8,0), Cursor=Cursors.Hand }; if(primary) { b.Background=Brush("PrimaryButton"); b.Foreground=AccentButtonText; } b.Click+=(s,e)=>action(); return b; }
 public static ComboBox Combo(IEnumerable<string> items,string selected) { var b=new ComboBox { MinWidth=145, MinHeight=38, Margin=new Thickness(0,0,12,0) }; foreach(string x in items) b.Items.Add(x); b.SelectedItem=selected; if(b.SelectedIndex<0) b.SelectedIndex=0; return b; }
 public static BitmapSource Bitmap(string path) {return CoverFraming.Load(path,520);}
 public static void Error(Window owner,string text) { MessageBox.Show(owner,text,"Backlauncher",MessageBoxButton.OK,MessageBoxImage.Warning); }
 public static void InstallStyles(Application app) {ThemeFonts.Apply(null,null);ThemeColors.Install(app);app.Resources["ListRowSeparator"]=UI.Brush("RowSeparator");app.Resources["ListHeaderSeparator"]=UI.Line;app.Resources["ListHeaderThickness"]=new Thickness(0,0,1,1);
  string x=@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='DarkScrollPage' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='DarkScrollThumb' TargetType='Thumb'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Thumb'><Border x:Name='thumb' Background='#59677D' CornerRadius='4' Margin='2'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='thumb' Property='Background' Value='#88BFD7'/></Trigger><Trigger Property='IsDragging' Value='True'><Setter TargetName='thumb' Property='Background' Value='#BBDDEB'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='ScrollBar'><Setter Property='Width' Value='12'/><Setter Property='MinWidth' Value='12'/><Setter Property='MinHeight' Value='12'/><Setter Property='Background' Value='#151A24'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='{TemplateBinding Background}'><Track x:Name='PART_Track' Orientation='{TemplateBinding Orientation}' Minimum='{TemplateBinding Minimum}' Maximum='{TemplateBinding Maximum}' Value='{TemplateBinding Value}' ViewportSize='{TemplateBinding ViewportSize}' IsDirectionReversed='True'><Track.DecreaseRepeatButton><RepeatButton x:Name='less' Command='ScrollBar.PageUpCommand' Style='{StaticResource DarkScrollPage}'/></Track.DecreaseRepeatButton><Track.Thumb><Thumb Style='{StaticResource DarkScrollThumb}'/></Track.Thumb><Track.IncreaseRepeatButton><RepeatButton x:Name='more' Command='ScrollBar.PageDownCommand' Style='{StaticResource DarkScrollPage}'/></Track.IncreaseRepeatButton></Track></Grid><ControlTemplate.Triggers><Trigger Property='Orientation' Value='Horizontal'><Setter TargetName='PART_Track' Property='IsDirectionReversed' Value='False'/><Setter TargetName='less' Property='Command' Value='ScrollBar.PageLeftCommand'/><Setter TargetName='more' Property='Command' Value='ScrollBar.PageRightCommand'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter><Style.Triggers><Trigger Property='Orientation' Value='Horizontal'><Setter Property='Width' Value='Auto'/><Setter Property='Height' Value='12'/></Trigger></Style.Triggers></Style>
  <Style TargetType='Window'><Setter Property='Background' Value='{DynamicResource ColorDialogBackground}'/><Setter Property='Foreground' Value='#EDF0F8'/><Setter Property='FontFamily' Value='{DynamicResource InterfaceFont}'/><Setter Property='FontSize' Value='14'/></Style>
  <Style TargetType='Button'><Setter Property='HorizontalContentAlignment' Value='Center'/><Setter Property='VerticalContentAlignment' Value='Center'/><Setter Property='Background' Value='#2B3143'/><Setter Property='Foreground' Value='{DynamicResource ColorButtonText}'/><Setter Property='BorderThickness' Value='0'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='5' Padding='{TemplateBinding Padding}' BorderBrush='Transparent' BorderThickness='2'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.78'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='TextBox'><Setter Property='Background' Value='{DynamicResource ColorInputBackground}'/><Setter Property='Foreground' Value='{DynamicResource ColorInputText}'/><Setter Property='CaretBrush' Value='#BBDDEB'/><Setter Property='BorderBrush' Value='#3A435B'/><Setter Property='Padding' Value='10,8'/><Setter Property='VerticalContentAlignment' Value='Center'/></Style>
  <Style TargetType='ComboBox'><Setter Property='Padding' Value='10,8'/><Setter Property='Foreground' Value='{DynamicResource ColorInputText}'/><Setter Property='Background' Value='{DynamicResource ColorInputBackground}'/><Setter Property='BorderBrush' Value='#3A435B'/><Setter Property='VerticalContentAlignment' Value='Center'/><Setter Property='ScrollViewer.HorizontalScrollBarVisibility' Value='Disabled'/><Setter Property='ScrollViewer.VerticalScrollBarVisibility' Value='Auto'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'><Grid><ToggleButton Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' Focusable='False' IsChecked='{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}' ClickMode='Press'><ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border x:Name='frame' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='4'><Path Data='M 0,0 L 4,4 8,0' Stroke='#BBDDEB' StrokeThickness='1.4' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Width='8' Height='4' Stretch='Fill' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0'/></Border><ControlTemplate.Triggers></ControlTemplate.Triggers></ControlTemplate></ToggleButton.Template></ToggleButton><ContentPresenter Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' Margin='11,0,32,0' VerticalAlignment='Center' IsHitTestVisible='False'/><Popup Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False'><Border MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}' Background='{DynamicResource ColorInputBackground}' BorderBrush='#3A435B' BorderThickness='1' CornerRadius='4' Padding='4'><ScrollViewer MaxHeight='320'><ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/></ScrollViewer></Border></Popup></Grid><ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.5'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='ComboBoxItem'><Setter Property='Padding' Value='10,8'/><Setter Property='Foreground' Value='{DynamicResource ColorInputText}'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'><Border x:Name='item' Background='Transparent' CornerRadius='3' Padding='{TemplateBinding Padding}'><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='item' Property='Background' Value='#303F50'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter TargetName='item' Property='Background' Value='#30475A'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='DatePicker'><Setter Property='Foreground' Value='{DynamicResource ColorInputText}'/><Setter Property='Background' Value='{DynamicResource ColorInputBackground}'/><Setter Property='Padding' Value='2'/><Setter Property='Height' Value='38'/></Style>
  <Style TargetType='DatePickerTextBox'><Setter Property='Foreground' Value='{DynamicResource ColorInputText}'/><Setter Property='CaretBrush' Value='#BBDDEB'/><Setter Property='Background' Value='{DynamicResource ColorInputBackground}'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='DatePickerTextBox'><Border Background='{TemplateBinding Background}' Padding='6,3'><ScrollViewer x:Name='PART_ContentHost'/></Border></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='ToolTip'><Setter Property='Background' Value='#1C2130'/><Setter Property='Foreground' Value='#EDF0F8'/><Setter Property='BorderBrush' Value='#3A435B'/><Setter Property='Padding' Value='10'/></Style>
  <Style TargetType='GridViewColumnHeader'><Setter Property='Background' Value='{DynamicResource ListHeaderBackground}'/><Setter Property='Foreground' Value='{DynamicResource ColorHeaderText}'/><Setter Property='Padding' Value='10,13'/><Setter Property='HorizontalContentAlignment' Value='Left'/><Setter Property='FontSize' Value='10'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='GridViewColumnHeader'><Grid><Border Background='{TemplateBinding Background}' BorderBrush='{DynamicResource ListHeaderSeparator}' BorderThickness='{DynamicResource ListHeaderThickness}' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border><Thumb x:Name='PART_HeaderGripper' Width='5' HorizontalAlignment='Right' Cursor='SizeWE'><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='Transparent'/></ControlTemplate></Thumb.Template></Thumb></Grid></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='ListViewItem'><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Foreground' Value='#EDF0F8'/><Setter Property='Height' Value='98'/><Setter Property='Padding' Value='0'/><Setter Property='HorizontalContentAlignment' Value='Stretch'/><Setter Property='VerticalContentAlignment' Value='Center'/><Setter Property='BorderBrush' Value='{DynamicResource ListRowSeparator}'/><Setter Property='BorderThickness' Value='{Binding SeparatorThickness}'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListViewItem'><Grid><Border Background='Transparent' BorderThickness='{TemplateBinding BorderThickness}' Padding='0,4'><GridViewRowPresenter Content='{TemplateBinding Content}' Columns='{Binding View.Columns, RelativeSource={RelativeSource AncestorType=ListView}}' VerticalAlignment='Center'/></Border><Border x:Name='row' VerticalAlignment='Top' IsHitTestVisible='False' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'><Border.RenderTransform><TranslateTransform Y='{Binding SeparatorOffset}'/></Border.RenderTransform></Border></Grid><ControlTemplate.Triggers></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  </ResourceDictionary>";
  app.Resources.MergedDictionaries.Add((ResourceDictionary)ThemeColors.Parse(x));
  string filterStyles=@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style TargetType='ContextMenu'><Setter Property='OverridesDefaultStyle' Value='True'/><Setter Property='Background' Value='#1C2130'/><Setter Property='BorderBrush' Value='#353E50'/><Setter Property='BorderThickness' Value='1'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ContextMenu'><Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' Padding='{TemplateBinding Padding}' CornerRadius='5'><ScrollViewer MaxHeight='450' HorizontalScrollBarVisibility='Disabled' VerticalScrollBarVisibility='Auto' Background='{TemplateBinding Background}'><ItemsPresenter KeyboardNavigation.DirectionalNavigation='Cycle'/></ScrollViewer></Border></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='MenuItem'><Setter Property='Foreground' Value='#EDF0F8'/><Setter Property='Padding' Value='4'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'><Border x:Name='b' Padding='{TemplateBinding Padding}' Background='Transparent' CornerRadius='4'><ContentPresenter ContentSource='Header'/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='#2B3B4D'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='CheckBox'><Setter Property='Foreground' Value='#EDF0F8'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'><Grid Margin='5,6'><Grid.ColumnDefinitions><ColumnDefinition Width='20'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions><Border x:Name='box' Width='18' Height='18' BorderBrush='#8292A9' BorderThickness='1' CornerRadius='3' Background='#202636'><TextBlock x:Name='tick' Text='✓' Foreground='#172C38' Visibility='Collapsed' FontSize='14' HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ContentPresenter Grid.Column='1' Margin='10,0,0,0' VerticalAlignment='Center'/></Grid><ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='tick' Property='Visibility' Value='Visible'/><Setter TargetName='box' Property='Background' Value='#BBDDEB'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#FFFFFF'/><Setter TargetName='box' Property='BorderThickness' Value='2'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  </ResourceDictionary>";
  app.Resources.MergedDictionaries.Add((ResourceDictionary)ThemeColors.Parse(filterStyles));
 }
}
public class EntryCommand : ICommand {
 readonly Action action;readonly Func<bool> can;public EntryCommand(Action value,Func<bool> enabled=null){action=value;can=enabled;}public bool CanExecute(object p){return can==null||can();}public void Execute(object p){if(CanExecute(p))action();}public event EventHandler CanExecuteChanged{add{CommandManager.RequerySuggested+=value;}remove{CommandManager.RequerySuggested-=value;}}
}
public class EntryRow : System.ComponentModel.INotifyPropertyChanged {
 public bool HasPrevious{get;set;}public Thickness SeparatorThickness{get{return HasPrevious?new Thickness(0,1,0,0):new Thickness(0);}}
 double listSpacing;
 internal double ListSpacing{
  get{return listSpacing;}
  set{if(listSpacing==value)return;listSpacing=value;NotifyRow("RowSpacing");NotifyRow("SeparatorOffset");}
 }
 public Thickness RowSpacing{get{return new Thickness(0,HasPrevious?listSpacing:0,0,0);}}
 public double SeparatorOffset{get{return HasPrevious?-listSpacing/2:0;}}
 double labelOpacity=1;
 public double LabelOpacity{
  get{return labelOpacity;}
  internal set{if(labelOpacity==value)return;labelOpacity=value;NotifyRow("LabelOpacity");}
 }
 Thickness labelPadding=new Thickness(6,2,6,2);
 public Thickness LabelPadding{
  get{return labelPadding;}
  internal set{if(labelPadding==value)return;labelPadding=value;NotifyRow("LabelPadding");}
 }
 ListLabelFields labelFields;
 internal ListLabelFields LabelFields{
  get{return labelFields;}
  set{if(labelFields==value)return;labelFields=value;NotifyRow(Binding.IndexerName);}
 }
 [System.Runtime.CompilerServices.IndexerName("LabelEnabled")]
 public bool this[ListLabelFields field]{get{return (labelFields&field)!=0&&(field!=ListLabelFields.Start||Start.Length>0);}}
 public Brush MediaLabelBackground{get{return UI.MediaColor(Item.Media);}}
 public Brush StatusLabelBackground{get{return ThemeColors.StatusBackground(Item.Status)??StatusBrush;}}
 public Visibility BulkVisibility{get;set;}
 bool selected;public Action<bool> SelectionChanged;
 public bool Selected{get{return selected;}set{selected=value;if(SelectionChanged!=null)SelectionChanged(value);}}
 double coverScale=1,fontScale=1,thumbnailScale=1;
 public double Scale{get{return coverScale;}}
 public string Notes{get{return Item.Notes??"";}}
 public Visibility ScoreVisibility{get{return Item.Score.HasValue?Visibility.Visible:Visibility.Collapsed;}}
 bool lastOpenedVisible=true;
 public Visibility LastOpenedVisibility{get{return lastOpenedVisible?Visibility.Visible:Visibility.Collapsed;}}
 internal void SetLastOpenedVisible(bool visible){if(lastOpenedVisible==visible)return;lastOpenedVisible=visible;if(PropertyChanged!=null)PropertyChanged(this,new System.ComponentModel.PropertyChangedEventArgs("LastOpenedVisibility"));}
 public Visibility NotesVisibility{get{return string.IsNullOrWhiteSpace(Item.Notes)?Visibility.Collapsed:Visibility.Visible;}}
 public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
 public double Text12{get{return 12*(.6+.6*coverScale)*fontScale/coverScale;}} public double Text14{get{return 14*(.6+.6*coverScale)*fontScale/coverScale;}} public double Text16{get{return 16*(.6+.6*coverScale)*fontScale/coverScale;}} public double Text22{get{return 22*(.6+.6*coverScale)*fontScale/coverScale;}}
 public double RowHeight{get{return Math.Max((CoverFraming.ListHeight*thumbnailScale+8)*coverScale+8,44*(.6+.6*coverScale)*fontScale+8);}}
 public double ThumbnailWidth{get{return CoverFraming.ListWidth*thumbnailScale;}}public double ThumbnailHeight{get{return CoverFraming.ListHeight*thumbnailScale;}}
 public double CoverWidth{get{return CoverFraming.ListWidth*thumbnailScale*coverScale;}}
 public double CoverHeight{get{return CoverFraming.ListHeight*thumbnailScale*coverScale;}}
 internal void SetCoverScale(double scale,double textScale=1,double coverSize=1){if(coverScale==scale&&fontScale==textScale&&thumbnailScale==coverSize)return;coverScale=scale;fontScale=textScale;thumbnailScale=coverSize;if(PropertyChanged!=null){PropertyChanged(this,new System.ComponentModel.PropertyChangedEventArgs("CoverWidth"));PropertyChanged(this,new System.ComponentModel.PropertyChangedEventArgs("CoverHeight"));PropertyChanged(this,new System.ComponentModel.PropertyChangedEventArgs("Scale"));foreach(string name in new[]{"Text12","Text14","Text16","Text22","RowHeight","ThumbnailWidth","ThumbnailHeight"})PropertyChanged(this,new System.ComponentModel.PropertyChangedEventArgs(name));}}
 public bool CoverLaunchEnabled{get;set;} public ICommand CoverOpen{get{return CoverLaunchEnabled?Open:null;}} public Visibility OpenVisibility{get{return CoverLaunchEnabled?Visibility.Collapsed:Visibility.Visible;}} public Entry Item { get; private set; }
 public string Title { get { return Item.Title; } }
 public string Media { get { return Item.Media; } }
 public string Status { get { return Item.Status; } }
 bool coloredMedia;public Brush MediaBrush{get{return coloredMedia?UI.MediaColor(Item.Media):UI.Muted;}}
 internal void SetMediaColors(bool value){if(coloredMedia==value)return;coloredMedia=value;if(PropertyChanged!=null)PropertyChanged(this,new System.ComponentModel.PropertyChangedEventArgs("MediaBrush"));}
 public Brush StatusBrush { get { return UI.StatusColor(Item.Status); } }
 public string Progress { get { return Logic.HasProgress(Item.Media)?Logic.ProgressText(Item).Replace("Chapters","Ch.").Replace("Volumes","Vol."):"—"; } }
 internal void NotifyProgressChanged(){NotifyRow("Progress");NotifyRow("CounterText");}
 internal void SetPrevious(bool value){if(HasPrevious==value)return;HasPrevious=value;NotifyRow("SeparatorThickness");NotifyRow("RowSpacing");NotifyRow("SeparatorOffset");}
 void NotifyRow(string name){var changed=PropertyChanged;if(changed!=null)changed(this,new System.ComponentModel.PropertyChangedEventArgs(name));}
 public string CounterText{get{return Logic.HasProgress(Item.Media)?Item.Progress+(Item.Total>0?" / "+Item.Total:""):"—";}}
 public Visibility QuickVisibility{get{return Logic.ShowQuickProgress(Item)?Visibility.Visible:Visibility.Collapsed;}}
 public string Score { get { return Item.Score.HasValue?Item.Score.Value.ToString("0.#"):"—"; } }
 public string LastOpened { get { return Item.LastOpened.HasValue?Item.LastOpened.Value.ToLocalTime().ToString("dd MMM yyyy · HH:mm"):"Never opened"; } }
 public string Start { get {return Item.Media=="Movie"?"":Item.Start.HasValue?Item.Start.Value.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture):"—";} }
 public string End { get {return Item.End.HasValue?Item.End.Value.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture):"—";} }
 public string Initial { get { return string.IsNullOrWhiteSpace(Item.Title)?"?":Item.Title.Substring(0,1).ToUpper(); } }
 WeakReference cover;bool coverMissing;
 public BitmapSource Cover { get {var image=cover==null?null:cover.Target as BitmapSource;if(image!=null||coverMissing)return image;try{image=CoverFraming.Image(Item,CoverFraming.ListWidth,CoverFraming.ListHeight);}catch{}if(image==null)coverMissing=true;else cover=new WeakReference(image);return image;} }
 public ICommand Open { get; private set; } public ICommand Edit { get; private set; }public ICommand Increment{get;private set;}
 public EntryRow(Entry e,Action open,Action edit,Action<int> adjust=null) { Item=e; Open=new EntryCommand(open); Edit=new EntryCommand(edit);Increment=new EntryCommand(()=>adjust(1),()=>adjust!=null&&Logic.CanAdjustProgress(e,1)); }
}
public class MultiFilter : StackPanel {
 readonly string[] options;readonly HashSet<string> selected;readonly List<CheckBox> checks=new List<CheckBox>();
 readonly Button button;readonly string allLabel;ContextMenu menu;bool changing;
 public event EventHandler Changed;
 public IEnumerable<string> Selected{get{return options.Where(selected.Contains);}}
 public MultiFilter(string label,string all,IEnumerable<string> values){
  options=values.ToArray();selected=new HashSet<string>(options);allLabel=all;
  Margin=new Thickness(0,0,12,8);Children.Add(InteractionStyles.FilterLabel(label));
  button=UI.Button(all,OpenMenu);button.Background=UI.FilterButton;button.MinWidth=150;button.Height=38;button.Padding=new Thickness(10,6,10,6);button.Margin=new Thickness(0);button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
  Children.Add(button);UpdateLabel();
 }
 void EnsureMenu(){
  if(menu!=null)return;
  menu=new ContextMenu{Background=UI.Paper,Foreground=UI.Text,BorderBrush=UI.Line,Padding=new Thickness(10),MinWidth=230};
  var actions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,6)};
  actions.Children.Add(UI.Button("All",()=>SetSelection(options)));actions.Children.Add(UI.Button("None",()=>SetSelection(new string[0])));
  menu.Items.Add(new MenuItem{Header=actions,StaysOpenOnClick=true,Focusable=false});
  foreach(string option in options){
   var check=new CheckBox{Content=option,IsChecked=selected.Contains(option),Foreground=UI.Text,Padding=new Thickness(8,6,8,6),MinWidth=180,Cursor=Cursors.Hand};
   checks.Add(check);RoutedEventHandler update=(s,e)=>{if(changing)return;string value=(string)check.Content;if(check.IsChecked==true)selected.Add(value);else selected.Remove(value);Notify();};
   check.Checked+=update;check.Unchecked+=update;menu.Items.Add(new MenuItem{Header=check,StaysOpenOnClick=true});
  }
 }
 public void SetSelection(IEnumerable<string> values){
  var next=new HashSet<string>(values);selected.Clear();foreach(string option in options)if(next.Contains(option))selected.Add(option);
  changing=true;try{foreach(var check in checks)check.IsChecked=selected.Contains((string)check.Content);}finally{changing=false;}Notify();
 }
 void UpdateLabel(){button.Content=UI.DropDownLabel(selected.Count==options.Length?allLabel:selected.Count==0?"None":selected.Count==1?selected.First():selected.Count+" selected");}
 void Notify(){UpdateLabel();if(Changed!=null)Changed(this,EventArgs.Empty);}
 internal void OpenMenu(){EnsureMenu();menu.PlacementTarget=button;menu.Placement=PlacementMode.Bottom;menu.IsOpen=true;}
 internal ContextMenu MenuControl{get{EnsureMenu();return menu;}}
}
public partial class MainWindow : Window {
 readonly Dictionary<Entry,CoverCard> coverCards=new Dictionary<Entry,CoverCard>();
 string coverGrouping;
 CheckBox showLastOpened;double lastOpenedWidth=155;Style lastOpenedHeaderStyle;bool? appliedLastVisibility;
 bool sortReversed;string displayedSort;DataTemplate ascendingHeader,descendingHeader;
CheckBox showMediaLabels;
 const double CoverMinimum=.5,CoverMaximum=1.15,ListMinimum=.75,ListMaximum=1.5;
 internal string retroArchPath,retroLastCore;
 static readonly string[] columnNames={"TITLE","MEDIA","STATUS","PROGRESS","SCORE","START","END","LAST OPENED",""};
 static readonly double[] columnMinimum={200,85,95,128,80,90,90,140,150},columnShare={3,1,1,1,.5,1,1,1.5,1};

 static readonly System.ComponentModel.DependencyPropertyDescriptor columnWidth=System.ComponentModel.DependencyPropertyDescriptor.FromProperty(GridViewColumn.WidthProperty,typeof(GridViewColumn));
 EventHandler columnWidthChanged;List<ColumnSetting> rememberedColumns;
 Button undoDelete;bool fittingColumns;Dictionary<string,double> columnWeights=new Dictionary<string,double>();
 CheckBox closeAfterLaunch;Slider entrySize;double coverScale=1,listScale=1;bool changingSize;
 Library data; WrapPanel cards; GroupFlowPanel groupedCards; ScrollViewer cardScroll; ListView table; Grid results; TextBox search; MultiFilter media,state; ComboBox sort,groupBy; Button coversButton,listButton; string currentView; TextBlock count; bool ready; bool preview;bool launching,lastMaximized;System.Windows.Threading.DispatcherTimer optionsTimer;
 public MainWindow(Library library,bool isPreview=false) {
  UI.ConfigureWindow(this);Background=UI.Brush("#11141D");
  data=library; preview=isPreview; currentView=library.ViewMode=="List"?"List":"Covers"; Title="Backlauncher"; Width=1240; Height=850; MinWidth=780; MinHeight=550; WindowStartupLocation=WindowStartupLocation.CenterScreen;
  var remembered=preview?new ViewSettings():OptionsStore.Load();if(remembered.ViewMode=="List"||remembered.ViewMode=="Covers")currentView=remembered.ViewMode;
  var root=new DockPanel { Margin=new Thickness(30,24,20,16) }; InitializeBackground(root,remembered);
  var filters=new WrapPanel { Margin=new Thickness(0,0,0,16) };
  search=new TextBox { Width=220, Height=38, Margin=new Thickness(0,0,12,8), ToolTip="Search by title" }; search.TextChanged+=(s,e)=>ScheduleSearchRefresh();
  var searchBox=new StackPanel();searchContainer=searchBox; searchBox.Children.Add(UI.Label("SEARCH TITLE",10,UI.Muted)); search.ToolTip="Search by title";searchBox.Children.Add(search); filters.Children.Add(searchBox);
  media=new MultiFilter("MEDIA","All media",Logic.Media); state=new MultiFilter("STATUS","All statuses",Logic.States); filters.Children.Add(media); filters.Children.Add(state);
  sort=UI.Combo(new[]{"Title","Last opened","Media","Status","Progress","Score","Start date","End date","Recently added"},"Last opened"); sort.Background=UI.FilterButton;sort.Foreground=UI.Brush("FilterText");sort.MinWidth=185; AddFilter(filters,"SORT BY",sort);
  groupBy=UI.Combo(new[]{"None","Media","Status"},"None");groupBy.Background=UI.FilterButton;groupBy.Foreground=UI.Brush("FilterText");groupBy.MinWidth=135;AddFilter(filters,"GROUP BY",groupBy);System.Windows.Automation.AutomationProperties.SetName(groupBy,"Group by");groupBy.SelectionChanged+=(s,e)=>Refresh();
  var views=new StackPanel { Margin=new Thickness(8,0,0,8) }; views.VerticalAlignment=VerticalAlignment.Bottom; var viewButtons=new StackPanel { Orientation=Orientation.Horizontal };
  coversButton=ViewButton("Covers","M 1,1 L 8,1 8,8 1,8 Z M 12,1 L 19,1 19,8 12,8 Z M 1,12 L 8,12 8,19 1,19 Z M 12,12 L 19,12 19,19 12,19 Z");
  listButton=ViewButton("List","M 1,3 L 3,3 M 7,3 L 19,3 M 1,10 L 3,10 M 7,10 L 19,10 M 1,17 L 3,17 M 7,17 L 19,17");
  viewButtons.Children.Add(coversButton); viewButtons.Children.Add(listButton); views.Children.Add(viewButtons); filters.Children.Add(views);
  var add=UI.Button("+ New entry",()=>Edit(null),true);add.Height=38;add.Padding=new Thickness(12,6,12,6);add.Margin=new Thickness(12,10,0,8);add.VerticalAlignment=VerticalAlignment.Bottom;filters.Children.Add(add);
  media.Changed+=(s,e)=>Refresh(); state.Changed+=(s,e)=>Refresh(); sort.SelectionChanged+=(s,e)=>{sortReversed=false;Refresh();};
  DockPanel.SetDock(filters,Dock.Top); root.Children.Add(filters);
  var footer=new DockPanel { Margin=new Thickness(0,12,10,0) }; count=UI.Label("",12,UI.Muted);count.VerticalAlignment=VerticalAlignment.Center; footer.Children.Add(count);var about=optionsButton=UI.Button("More options",OptionsAction);about.Padding=new Thickness(10,4,10,4);about.Margin=new Thickness(14,0,0,0);SetOptionsIcon();footer.Children.Add(about);undoDelete=UI.Button("Cancel",EndBulk);undoDelete.Visibility=Visibility.Collapsed;undoDelete.Padding=new Thickness(10,4,10,4);undoDelete.Margin=new Thickness(8,0,0,0);footer.Children.Add(undoDelete); var controls=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};showMediaLabels=new CheckBox{Content="Show media labels",IsChecked=remembered.ShowMediaLabels??true,Foreground=UI.Text,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,20,0),ToolTip="Show media labels on covers"};showMediaLabels.Checked+=(a,b)=>UpdateMediaLabels();showMediaLabels.Unchecked+=(a,b)=>UpdateMediaLabels();showLastOpened=new CheckBox{Content="Show last opened",IsChecked=remembered.ShowLastOpened??true,Foreground=UI.Text,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,16,0)};showLastOpened.Checked+=(a,b)=>{UpdateLastOpened();ScheduleSettings();};showLastOpened.Unchecked+=(a,b)=>{UpdateLastOpened();ScheduleSettings();};var sizeLabel=UI.Label("Entry size",12,UI.Muted);sizeLabel.VerticalAlignment=VerticalAlignment.Center;controls.Children.Add(sizeLabel);entrySize=new Slider{Minimum=CoverMinimum,Maximum=CoverMaximum,Value=1,Width=130,TickFrequency=0.05,IsSnapToTickEnabled=true,Margin=new Thickness(10,0,22,0),VerticalAlignment=VerticalAlignment.Center,ToolTip="Entry and cover size"};System.Windows.Automation.AutomationProperties.SetName(entrySize,"Entry size");controls.Children.Add(entrySize);closeAfterLaunch=new CheckBox{Content="Close after launch",IsChecked=remembered.CloseAfterLaunch??false,Foreground=UI.Text,VerticalAlignment=VerticalAlignment.Center};closeAfterLaunch.Checked+=(a,b)=>ScheduleSettings();closeAfterLaunch.Unchecked+=(a,b)=>ScheduleSettings();footer.Children.Add(controls);entrySize.ValueChanged+=(a,b)=>{if(changingSize||!ready)return;if(currentView=="List")listScale=entrySize.Value;else coverScale=entrySize.Value;RequestEntryResize();ScheduleSettings();};entrySize.AddHandler(Thumb.DragStartedEvent,new DragStartedEventHandler((s,e)=>draggingSize=true));entrySize.AddHandler(Thumb.DragCompletedEvent,new DragCompletedEventHandler((s,e)=>{draggingSize=false;FlushEntryResize();}));Closed+=(s,e)=>{if(resizeTimer!=null)resizeTimer.Stop();}; DockPanel.SetDock(footer,Dock.Bottom); root.Children.Add(footer);
  cards=new WrapPanel { Orientation=Orientation.Horizontal };groupedCards=new GroupFlowPanel();var coverContent=new StackPanel();coverContent.Children.Add(cards);coverContent.Children.Add(groupedCards);cardScroll=new ScrollViewer { FocusVisualStyle=null, Content=coverContent, VerticalScrollBarVisibility=ScrollBarVisibility.Auto, HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled };
  results=new Grid();results.Children.Add(cardScroll);InitializeEditorPanel(root);
  RestoreSettings(remembered);optionsTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(600)};optionsTimer.Tick+=(s,e)=>{optionsTimer.Stop();TrySaveSettings(false);};
  LocationChanged+=(s,e)=>ScheduleSettings();SizeChanged+=(s,e)=>ScheduleSettings();StateChanged+=(s,e)=>{if(WindowState!=WindowState.Minimized)lastMaximized=WindowState==WindowState.Maximized;ScheduleSettings();};
  Closing+=(s,e)=>{if(optionsTimer!=null)optionsTimer.Stop();TrySaveSettings(!launching);};ready=true; Refresh();
  Closed+=(s,e)=>{if(table==null)return;foreach(var column in ((GridView)table.View).Columns)columnWidth.RemoveValueChanged(column,columnWidthChanged);};
  KeyDown+=(s,e)=> { if(e.Key==Key.N && Keyboard.Modifiers==ModifierKeys.Control) Edit(null); if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control){HideSearchBox=false;search.Focus();} };
 }
 void AddFilter(Panel panel,string name,ComboBox b) { var p=new StackPanel { Margin=new Thickness(0,0,0,8) }; p.Children.Add(InteractionStyles.FilterLabel(name)); b.Height=38; p.Children.Add(b); panel.Children.Add(p); }
 static bool Finite(double value){return !double.IsNaN(value)&&!double.IsInfinity(value);}
 void RestoreSettings(ViewSettings settings){if(settings==null)return;inlineEditorEnabled=settings.InlineEditor??settings.ListInlineEditor??settings.CoverInlineEditor??true;launchFromListCover=settings.LaunchFromListCover??false;launchFromCover=settings.LaunchFromCover;coverDetails=(settings.CoverDetails??CoverDetailFields.All)&CoverDetailFields.All;coverMediaPosition=settings.CoverMediaPosition==CoverLabelPosition.BelowTitle?CoverLabelPosition.TopLeft:settings.CoverMediaPosition;coverStatusPosition=settings.CoverStatusPosition;coverVerticalSpacing=CoverFraming.Clamp(settings.CoverVerticalSpacing??24,0,64,24);coverBackgroundOpacity=CoverFraming.Clamp(settings.CoverBackgroundOpacity??1,0,1,1);listGroupOpacity=CoverFraming.Clamp(settings.ListGroupOpacity??1,0,1,1);shareGroupRows=settings.ShareGroupRows??true;hideGroupSeparators=settings.HideGroupSeparators??false;coloredGroupSeparators=settings.ColoredGroupSeparators??false;coverBorderWidth=CoverFraming.Clamp(settings.CoverBorderWidth??1,0,6,1);coverHorizontalSpacing=CoverFraming.Clamp(settings.CoverHorizontalSpacing??16,0,64,16);coverGroupFontScale=ValidScale(settings.CoverGroupFontScale,.5,2);listGroupFontScale=ValidScale(settings.ListGroupFontScale,.5,2);coloredGroupNames=settings.ColoredGroupNames??false;groupLabelStyle=settings.GroupLabelStyle??false;hideListSeparators=settings.HideListSeparators??false;coloredListMedia=settings.ColoredListMedia??false;listLabelStyle=settings.ListLabelStyle;listLabelFields=(settings.ListLabelFields??ListLabelFields.All)&ListLabelFields.All;listVerticalSpacing=CoverFraming.Clamp(settings.ListVerticalSpacing,0,64,0);listLabelOpacity=CoverFraming.Clamp(settings.ListLabelOpacity??1,0,1,1);listLabelSize=CoverFraming.Clamp(settings.ListLabelSize??1,.5,2,1);twoLineCoverTitles=settings.TwoLineCoverTitles??false;listCoverScale=ValidScale(settings.ListCoverScale,.5,1.5);listFontScale=ValidScale(settings.ListFontScale>0?settings.ListFontScale:settings.FontScale,.85,1.5);coverFontScale=ValidScale(settings.CoverFontScale>0?settings.CoverFontScale:settings.FontScale,.85,1.5);retroArchPath=settings.RetroArchPath;retroLastCore=settings.RetroLastCore;RestoreColumns(settings.Columns);coverScale=ValidScale(settings.CoverScale,CoverMinimum,CoverMaximum);listScale=ValidScale(settings.ListScale,ListMinimum,ListMaximum);SyncEntrySize();search.Text=settings.Search??"";HideSearchBox=settings.HideSearchBox??false;if(settings.Media!=null)media.SetSelection(settings.Media);if(settings.States!=null)state.SetSelection(settings.States);if(sort.Items.Contains(settings.Sort))sort.SelectedItem=settings.Sort;if(groupBy.Items.Contains(settings.GroupBy))groupBy.SelectedItem=settings.GroupBy;sortReversed=settings.SortReversed;
  if(settings.HasBounds&&Finite(settings.Width)&&Finite(settings.Height)&&Finite(settings.Left)&&Finite(settings.Top)){
   double width=Math.Max(MinWidth,Math.Min(settings.Width,SystemParameters.VirtualScreenWidth)),height=Math.Max(MinHeight,Math.Min(settings.Height,SystemParameters.VirtualScreenHeight));Width=width;Height=height;
   var visible=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);var caption=new Rect(settings.Left,settings.Top,Math.Min(300,width),34);
   if(visible.IntersectsWith(caption)){WindowStartupLocation=WindowStartupLocation.Manual;Left=Math.Max(visible.Left-width+100,Math.Min(settings.Left,visible.Right-100));Top=Math.Max(visible.Top,Math.Min(settings.Top,visible.Bottom-34));}
  }
  lastMaximized=settings.Maximized;if(settings.Maximized)WindowState=WindowState.Maximized;
 }
 internal ViewSettings CurrentSettings(){Rect bounds=WindowState==WindowState.Normal?new Rect(Left,Top,Width,Height):RestoreBounds;return new ViewSettings{LaunchFromCover=launchFromCover,CoverDetails=coverDetails,CoverMediaPosition=coverMediaPosition,CoverStatusPosition=coverStatusPosition,CoverVerticalSpacing=coverVerticalSpacing,CoverBackgroundOpacity=coverBackgroundOpacity,ListLabelStyle=listLabelStyle,ListLabelFields=listLabelFields,ListVerticalSpacing=listVerticalSpacing,ListLabelOpacity=listLabelOpacity,ListLabelSize=listLabelSize,ColoredListMedia=coloredListMedia,HideGroupSeparators=hideGroupSeparators,ColoredGroupSeparators=coloredGroupSeparators,CoverBorderWidth=coverBorderWidth,CoverHorizontalSpacing=coverHorizontalSpacing,HideSearchBox=hideSearchBox,InlineEditor=inlineEditorEnabled,ListInlineEditor=inlineEditorEnabled,CoverInlineEditor=inlineEditorEnabled,LaunchFromListCover=launchFromListCover,ListGroupOpacity=listGroupOpacity,CustomBackground=backgroundOptions.Copy(),CoverGroupFontScale=coverGroupFontScale,ListGroupFontScale=listGroupFontScale,GroupLabelStyle=groupLabelStyle,HideListSeparators=hideListSeparators,ColoredGroupNames=coloredGroupNames,TwoLineCoverTitles=twoLineCoverTitles,ListCoverScale=listCoverScale,TitleFontFamily=ThemeFonts.Titles,InterfaceFontFamily=ThemeFonts.Interface,Colors=ThemeColors.Snapshot(),ShareGroupRows=shareGroupRows,ListFontScale=listFontScale,CoverFontScale=coverFontScale,Columns=table==null?rememberedColumns:((GridView)table.View).Columns.Select(c=>new ColumnSetting{Header=Convert.ToString(c.Header),Width=Convert.ToString(c.Header)=="LAST OPENED"&&c.Width==0?lastOpenedWidth:c.Width}).ToList(),CloseAfterLaunch=closeAfterLaunch.IsChecked==true,ShowMediaLabels=showMediaLabels.IsChecked==true,ShowLastOpened=showLastOpened.IsChecked==true,CoverScale=coverScale,ListScale=listScale,RetroArchPath=retroArchPath,RetroLastCore=retroLastCore,ViewMode=currentView,Sort=Convert.ToString(sort.SelectedItem),SortReversed=sortReversed,GroupBy=Convert.ToString(groupBy.SelectedItem),Search=search.Text,Media=media.Selected.ToList(),States=state.Selected.ToList(),HasBounds=!bounds.IsEmpty&&Finite(bounds.X)&&Finite(bounds.Y)&&bounds.Width>0&&bounds.Height>0,Width=bounds.IsEmpty?Width:bounds.Width,Height=bounds.IsEmpty?Height:bounds.Height,Left=bounds.IsEmpty?0:bounds.X,Top=bounds.IsEmpty?0:bounds.Y,Maximized=WindowState==WindowState.Maximized||WindowState==WindowState.Minimized&&lastMaximized};}
 void ScheduleSettings(){if(!ready||preview||optionsTimer==null)return;optionsTimer.Stop();optionsTimer.Start();}
 void TrySaveSettings(bool showError){if(preview||!ready)return;try{OptionsStore.Save(CurrentSettings());}catch(Exception ex){if(showError)UI.Error(this,"Could not remember the window settings.\n\n"+ex.Message);else if(count!=null)count.ToolTip="Could not save settings: "+ex.Message;}}
 internal void SetSort(string value){sort.SelectedItem=value;}
 static string HeaderSort(string header){switch(header){case "TITLE":return "Title";case "MEDIA":return "Media";case "STATUS":return "Status";case "PROGRESS":return "Progress";case "SCORE":return "Score";case "START":return "Start date";case "END":return "End date";case "LAST OPENED":return "Last opened";default:return null;}}
 internal void SortColumn(string header){string key=HeaderSort(header);if(key==null)return;if(Convert.ToString(sort.SelectedItem)==key){sortReversed=!sortReversed;Refresh();}else sort.SelectedItem=key;}
 void UpdateSortHeaders(){
  if(table==null)return;
  if(ascendingHeader==null){ascendingHeader=SortHeaderTemplate(false);descendingHeader=SortHeaderTemplate(true);}
  string current=Convert.ToString(sort.SelectedItem);bool defaultDescending=current=="Last opened"||current=="Recently added"||current=="Score"||current=="Progress";
  bool descending=defaultDescending!=sortReversed;
  foreach(var column in ((GridView)table.View).Columns){string key=HeaderSort(Convert.ToString(column.Header));bool active=key==current;column.HeaderTemplate=active?(descending?descendingHeader:ascendingHeader):null;if(key!=null){string resource="SortHeaderName"+key;string name=active?key+", sorted "+(descending?"descending":"ascending"):key;if(!Equals(table.Resources[resource],name))table.Resources[resource]=name;}}
 }
 static DataTemplate SortHeaderTemplate(bool descending){return (DataTemplate)ThemeColors.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><StackPanel Orientation='Horizontal'><TextBlock Text='{Binding}'/><Path Data='"+(descending?"M 0,0 L 4,4 8,0":"M 0,4 L 4,0 8,4")+"' Stroke='#BBDDEB' StrokeThickness='1.2' Width='8' Height='4' Stretch='Fill' Margin='6,0,0,0' VerticalAlignment='Center'/></StackPanel></DataTemplate>");}
 internal void SetGroup(string value){groupBy.SelectedItem=value;}
 internal string[] VisibleGroups{get{if(!IsListVisible)return groupedCards.Children.OfType<Border>().Select(b=>((TextBlock)((Border)((StackPanel)b.Child).Children[0]).Child).Text).ToArray();var groups=CollectionViewSource.GetDefaultView(table.ItemsSource).Groups;return groups==null?new string[0]:groups.Cast<CollectionViewGroup>().Select(g=>Convert.ToString(g.Name)).ToArray();}}
 internal void ResetFilters(){SetFilters("",Logic.Media,Logic.States);}
 Button ViewButton(string mode,string geometry) { var b=UI.Button("",()=>SetView(mode)); b.Width=46; b.Height=38; b.Padding=new Thickness(10,7,10,7); b.ToolTip=mode; System.Windows.Automation.AutomationProperties.SetName(b,"View "+mode); b.Content=new System.Windows.Shapes.Path { Data=Geometry.Parse(geometry), Stroke=UI.Muted, StrokeThickness=1.6, Width=20, Height=20, Stretch=Stretch.Uniform }; return b; }
 internal void SetView(string mode) { if(currentView==mode)return; currentView=mode;SyncEntrySize(); ChangeView(); }
 internal bool IsListVisible { get { return table!=null&&table.Visibility==Visibility.Visible; } }
 internal int ListCount { get { return table==null?0:table.Items.Count; } }
 internal IEnumerable<string> TableHeaders {get{EnsureTable();return ((GridView)table.View).Columns.Select(c=>Convert.ToString(c.Header));}}
 internal void CaptureFilters(string path) {media.OpenMenu();media.MenuControl.UpdateLayout();Program.CaptureVisual(media.MenuControl,path);media.MenuControl.IsOpen=false;state.OpenMenu();state.MenuControl.UpdateLayout();Program.CaptureVisual(state.MenuControl,Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-estado.png"));state.MenuControl.IsOpen=false;}
 internal void SetFilters(string term,string medium,string status) { SetFilters(term,medium=="All media"?Logic.Media:new[]{medium},status=="All statuses"?Logic.States:new[]{status}); }
 internal void SetFilters(string term,IEnumerable<string> mediums,IEnumerable<string> states) {bool previous=ready;ready=false;try{search.Text=term;media.SetSelection(mediums);state.SetSelection(states);}finally{ready=previous;}Refresh();}
 void ChangeView() {
  if(!ready)return;data.ViewMode=currentView;
  Refresh();
 }
 void EnsureTable(){if(table!=null)return;table=CreateTable();table.Visibility=Visibility.Collapsed;results.Children.Add(table);RestoreColumns(rememberedColumns);}
 ListView CreateTable() {
  var list=new ListView { FocusVisualStyle=null, Background=backgroundImage==null?UI.Brush("ListBackground"):Brushes.Transparent, BorderBrush=Brushes.Transparent, BorderThickness=new Thickness(0), HorizontalContentAlignment=HorizontalAlignment.Stretch };
  list.Template=(ControlTemplate)ThemeColors.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ListView'><Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'><ScrollViewer x:Name='PART_ScrollViewer' Focusable='False' CanContentScroll='{TemplateBinding ScrollViewer.CanContentScroll}' Style='{DynamicResource {x:Static GridView.GridViewScrollViewerStyleKey}}'><ItemsPresenter/></ScrollViewer></Border></ControlTemplate>");
  ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Auto); VirtualizingStackPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetScrollUnit(list,ScrollUnit.Pixel);list.PreviewMouseWheel+=(sender,eventArgs)=>{ScrollListWheel(eventArgs.Delta);eventArgs.Handled=true;};list.AddHandler(GridViewColumnHeader.ClickEvent,new RoutedEventHandler((sender,eventArgs)=>{var header=eventArgs.OriginalSource as GridViewColumnHeader;if(header!=null&&header.Role==GridViewColumnHeaderRole.Normal&&header.Column!=null)SortColumn(Convert.ToString(header.Column.Header));}));
  var rowStyle=new Style(typeof(ListViewItem),(Style)Application.Current.FindResource(typeof(ListViewItem)));rowStyle.Setters.Add(new Setter(FrameworkElement.HeightProperty,new Binding("RowHeight")));rowStyle.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Binding("RowSpacing")));list.ItemContainerStyle=rowStyle;
  var grid=new GridView { AllowsColumnReorder=true }; list.View=grid;list.SizeChanged+=(sender,eventArgs)=>FitColumns();list.Loaded+=(sender,eventArgs)=>FitColumns();list.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((sender,eventArgs)=>{if(eventArgs.ViewportWidthChange!=0)FitColumns();}));
  UpdateListSeparators(list);list.GroupStyle.Add(CreateGroupStyle());
  AddColumn(grid,"TITLE",230,@"<Grid Margin='10,0,10,0' UseLayoutRounding='True'><Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions><Border Background='#2B3E4B' Tag='ListCover' Width='{Binding ThumbnailWidth}' Height='{Binding ThumbnailHeight}' Margin='0,0,8,0' CornerRadius='2'><Grid><TextBlock Text='{Binding Initial}' FontFamily='{DynamicResource TitleFont}' FontSize='22' Foreground='#BBDDEB' HorizontalAlignment='Center' VerticalAlignment='Center'/><Button Style='{DynamicResource EntryLink}' Command='{Binding CoverOpen}' IsHitTestVisible='{Binding CoverLaunchEnabled}' Focusable='{Binding CoverLaunchEnabled}' ToolTip='Open entry'><local:ListCoverPresenter/></Button><CheckBox IsChecked='{Binding Selected,Mode=TwoWay}' Visibility='{Binding BulkVisibility}' VerticalAlignment='Top' HorizontalAlignment='Left' ToolTip='Select entry'/></Grid></Border><Button Grid.Column='1' Margin='12,0,0,0' Command='{Binding Edit}' Style='{DynamicResource EntryLink}' ToolTip='Edit entry'>"+ListLabel("Title","<TextBlock x:Name='TextTitle' Text='{Binding Title}' FontFamily='{DynamicResource TitleFont}' FontSize='16' Foreground='{DynamicResource ColorEntryTitle}' TextTrimming='CharacterEllipsis' VerticalAlignment='Center'/>")+@"</Button><Border x:Name='LabelNotes' Grid.Column='2' Visibility='{Binding NotesVisibility}' Background='Transparent' Padding='3' Margin='5,0,0,0' VerticalAlignment='Center' Focusable='True' AutomationProperties.Name='Notes' ToolTipService.InitialShowDelay='300' ToolTipService.ShowDuration='60000'><Border.ToolTip><ToolTip DataContext='{Binding PlacementTarget.DataContext,RelativeSource={RelativeSource Self}}'><TextBlock Text='{Binding Notes}' TextWrapping='Wrap' MaxWidth='380' Foreground='#EDF0F8'/></ToolTip></Border.ToolTip><Path x:Name='IconNotes' Data='M 2,1 L 10,1 14,5 14,17 2,17 Z M 10,1 L 10,5 14,5 M 5,8 L 11,8 M 5,11 L 11,11 M 5,14 L 9,14' Stroke='#9DA8BF' StrokeThickness='1.2' Width='14' Height='16' Stretch='Uniform'/></Border></Grid>",ListLabelTrigger("Title","{DynamicResource ColorEntryTitle}")+ListLabelTrigger("Notes","{DynamicResource Color9DA8BF}","Stroke"));
  AddColumn(grid,"MEDIA",100,TextCell("Media"),ListLabelTrigger("Media","{Binding MediaLabelBackground}"));
  AddColumn(grid,"STATUS",110,TextCell("Status"),ListLabelTrigger("Status","{Binding StatusLabelBackground}"));
  AddColumn(grid,"PROGRESS",140,@"<Grid Margin='5,0' HorizontalAlignment='Left'><Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='Auto'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions><Grid Grid.Column='1' Margin='3,0'>"+ListLabel("Progress","<TextBlock x:Name='TextProgress' Text='{Binding CounterText}' ToolTip='{Binding Progress}' FontSize='12' Foreground='#9DA8BF' VerticalAlignment='Center'/>")+@"</Grid><Button Grid.Column='2' Content='+' Background='Transparent' Command='{Binding Increment}' Visibility='{Binding QuickVisibility}' MinWidth='26' MinHeight='28' Padding='4,2' ToolTip='Increase by one'/></Grid>",ListLabelTrigger("Progress","{DynamicResource Color9DA8BF}"));
  AddColumn(grid,"SCORE",75,"<Grid Margin='10,0'>"+ListLabel("Score",@"<StackPanel Orientation='Horizontal' VerticalAlignment='Center'><Path x:Name='IconScore' Data='M 8,0 L 10,5 16,6 12,10 13,16 8,13 3,16 4,10 0,6 6,5 Z' Width='11' Height='11' Fill='#BBDDEB' Stretch='Uniform' Margin='0,0,4,0' Visibility='{Binding ScoreVisibility}'/><TextBlock x:Name='TextScore' Text='{Binding Score}' FontSize='12' Foreground='#9DA8BF'/></StackPanel>")+"</Grid>",ListLabelTrigger("Score","{DynamicResource Color9DA8BF}","Fill"));
  AddColumn(grid,"START",110,TextCell("Start"),ListLabelTrigger("Start","{DynamicResource Color9DA8BF}"));
  AddColumn(grid,"END",110,TextCell("End"),ListLabelTrigger("End","{DynamicResource Color9DA8BF}"));
  AddColumn(grid,"LAST OPENED",155,TextCell("LastOpened"),ListLabelTrigger("LastOpened","{DynamicResource Color9DA8BF}"));
  AddColumn(grid,"",150,@"<StackPanel Orientation='Horizontal' HorizontalAlignment='Center' VerticalAlignment='Center'><Button Visibility='{Binding OpenVisibility}' Command='{Binding Open}' Background='{DynamicResource ColorPrimaryButton}' Foreground='{DynamicResource ColorAccentButtonText}' MinWidth='64' MinHeight='34' VerticalContentAlignment='Center' Padding='8,4' Margin='0,0,8,0' AutomationProperties.Name='Open'><StackPanel Orientation='Horizontal'><Path Data='M 0,0 L 7,4 0,8 Z' Fill='{DynamicResource ColorAccentButtonText}' Width='7' Height='8' Stretch='Fill' VerticalAlignment='Center' Margin='0,0,5,0'/><TextBlock Text='Open' FontSize='12' VerticalAlignment='Center'/></StackPanel></Button></StackPanel>");
  columnWidthChanged=(sender,eventArgs)=>{if(!fittingColumns&&ready){foreach(var column in grid.Columns)columnWeights[Convert.ToString(column.Header)]=column.Width;ScheduleSettings();}};
  foreach(var column in grid.Columns)columnWidth.AddValueChanged(column,columnWidthChanged);
  ((System.Collections.Specialized.INotifyCollectionChanged)grid.Columns).CollectionChanged+=(sender,eventArgs)=>{if(!fittingColumns)ScheduleSettings();};return list;
 }
 string TextCell(string field) {
  string visibility=field=="LastOpened"?" Visibility='{Binding LastOpenedVisibility}'":"";
  string foreground=field=="Media"?"{Binding MediaBrush}":field=="Status"?"{Binding StatusBrush}":"#9DA8BF";
  return "<Grid Margin='10,0'"+visibility+">"+ListLabel(field,"<TextBlock x:Name='Text"+field+"' Text='{Binding "+field+"}' Foreground='"+foreground+"' FontSize='12' VerticalAlignment='Center' TextTrimming='CharacterEllipsis'/>")+"</Grid>";
 }
 void AddColumn(GridView grid,string title,double width,string content,string triggers="") {foreach(int size in new[]{12,14,16,22})content=content.Replace("FontSize='"+size+"'","FontSize='{Binding Text"+size+"}'");content=content.Replace("<Button ","<Button FontSize='{Binding Text14}' "); var headerStyle=new Style(typeof(GridViewColumnHeader),(Style)Application.Current.FindResource(typeof(GridViewColumnHeader)));if(HeaderSort(title)!=null){headerStyle.Setters.Add(new Setter(AutomationProperties.NameProperty,new DynamicResourceExtension("SortHeaderName"+HeaderSort(title))));headerStyle.Setters.Add(new Setter(FrameworkElement.CursorProperty,Cursors.Hand));headerStyle.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,"Sort by "+HeaderSort(title)+". Click again to reverse."));}grid.Columns.Add(new GridViewColumn { Header=title,HeaderContainerStyle=headerStyle, Width=width, CellTemplate=(DataTemplate)ThemeColors.Parse("<DataTemplate xmlns:local='clr-namespace:BacklauncherApp;assembly="+typeof(MainWindow).Assembly.GetName().Name+"' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>"
   +(triggers.Length==0?"":"<DataTemplate.Resources><local:ListLabelContrastConverter x:Key='LabelContrast'/><local:ListLabelBackgroundConverter x:Key='LabelBackground'/></DataTemplate.Resources>")
   +"<Grid><Grid.LayoutTransform><ScaleTransform ScaleX=\'{Binding Scale}\' ScaleY=\'{Binding Scale}\'/></Grid.LayoutTransform>"+content+"</Grid>"+(triggers.Length==0?"":"<DataTemplate.Triggers>"+triggers+"</DataTemplate.Triggers>")+"</DataTemplate>") }); }
 public void Refresh(){Refresh(true);}
 void Refresh(bool rememberView){
  if(!ready)return;
  if(searchTimer!=null){rememberView|=searchTimer.IsEnabled;searchTimer.Stop();}undoDelete.IsEnabled=bulkMode||data.LastDeleted!=null||(data.DeletedBatch!=null&&data.DeletedBatch.Count>0);
  displayedSort=Convert.ToString(sort.SelectedItem);
  var items=Logic.Query(data.Entries,search.Text.Trim(),media.Selected,state.Selected,displayedSort,sortReversed).ToList();
  string grouping=Convert.ToString(groupBy.SelectedItem);bool grouped=grouping=="Media"||grouping=="Status";
  List<IGrouping<string,Entry>> groups=null;if(grouped){var order=grouping=="Media"?Logic.Media:Logic.States;groups=items.GroupBy(e=>grouping=="Media"?e.Media:e.Status).OrderBy(g=>Array.IndexOf(order,g.Key)).ToList();items=groups.SelectMany(g=>g).ToList();}
  count.Text=items.Count+" of "+data.Entries.Count+" entries";
  foreach(var b in new[]{coversButton,listButton}) { bool active=b==(currentView=="List"?listButton:coversButton); b.Background=active?UI.Accent:UI.Brush("#2B3143"); ((System.Windows.Shapes.Path)b.Content).Stroke=active?UI.Brush("#172C38"):UI.Muted; }
  bool asList=currentView=="List" && items.Count>0;if(asList)EnsureTable();UpdateSortHeaders();if(table!=null)table.Visibility=asList?Visibility.Visible:Visibility.Collapsed; cardScroll.Visibility=asList?Visibility.Collapsed:Visibility.Visible;
  // GroupItem's panel reports logical group counts even with ScrollUnit.Pixel.
  // Use physical scrolling for groups; keep pixel virtualization when ungrouped.
  if(table!=null){var seenGroups=new HashSet<string>();ScrollViewer.SetCanContentScroll(table,!grouped);table.ItemsSource=asList?new ObservableCollection<EntryRow>(items.Select(e=>new EntryRow(e,()=>Launch(e),()=>Edit(e),delta=>AdjustProgress(e,delta)){LabelFields=ActiveListLabels,LabelOpacity=listLabelOpacity,LabelPadding=ListLabelPadding,ListSpacing=listVerticalSpacing,HasPrevious=!seenGroups.Add(!grouped?"":grouping=="Media"?e.Media:e.Status),CoverLaunchEnabled=launchFromListCover,BulkVisibility=bulkMode?Visibility.Visible:Visibility.Collapsed,Selected=bulkSelection.Contains(e.Id),SelectionChanged=value=>SelectBulk(e.Id,value)})):null;}
  if(asList){var view=CollectionViewSource.GetDefaultView(table.ItemsSource);if(grouped)view.GroupDescriptions.Add(new PropertyGroupDescription(grouping));}
  cards.Visibility=grouped&&items.Count>0?Visibility.Collapsed:Visibility.Visible;groupedCards.Visibility=grouped?Visibility.Visible:Visibility.Collapsed;
  RefreshCoverCards(asList?new List<Entry>():items,asList?null:groups,grouping);
  if(items.Count==0) { var empty=new StackPanel { Margin=new Thickness(20,65,20,70), Width=600 }; empty.Children.Add(UI.Label(data.Entries.Count==0?"Your library starts here.":"No matches found.",27,UI.Text)); var t=UI.Label(data.Entries.Count==0?"Keep what you are watching, reading or playing in one place.":"Try another title or change the media and status filters.",16,UI.Muted); t.Margin=new Thickness(0,12,0,20); empty.Children.Add(t); if(data.Entries.Count==0) { var b=UI.Button("+ Add my first entry",()=>Edit(null),true); b.HorizontalAlignment=HorizontalAlignment.Left; empty.Children.Add(b);var steps=UI.Label("1. Add a title, choose its media and status, then pick a cover.\n\n2. Under Launch options, choose Web link and paste a URL, or choose Program or file and select an application or document. Put any arguments in their own field. You can also leave the target empty for now.\n\n3. Save the entry. Hover over its cover and click Open to launch it. Backlauncher saves the launch time. Close after launch controls whether this window closes. Use Edit to make changes.",14,UI.Muted);steps.Margin=new Thickness(0,24,0,0);empty.Children.Add(steps); } cards.Children.Add(empty); }
  ApplySize();UpdateLastOpened();if(rememberView)ScheduleSettings();
 }
 // Reuse cards still in the result set and release controls for filtered entries.
 void RefreshCoverCards(List<Entry> items,List<IGrouping<string,Entry>> groups,string grouping){
  if(coverGrouping!=grouping){
   cards.Children.Clear();
   foreach(Border group in groupedCards.Children)CoverGroupPanel(group).Children.Clear();
   groupedCards.Children.Clear();
   coverGrouping=grouping;
  }
  var retained=new HashSet<Entry>(items);
  foreach(var entry in coverCards.Keys.Where(e=>!retained.Contains(e)).ToArray())coverCards.Remove(entry);
  foreach(var entry in items){
   CoverCard card;
   if(!coverCards.TryGetValue(entry,out card)||!card.Matches(entry,coverFontScale,twoLineCoverTitles,bulkMode)){
    card=Card(entry);
    coverCards[entry]=card;
   }else card.UpdateDetails(entry);
  }
  if(groups==null||groups.Count==0){
   groupedCards.Children.Clear();
   UpdateCoverChildren(cards,items.Select(e=>coverCards[e]));
   return;
  }
  cards.Children.Clear();
  var oldGroups=groupedCards.Children.OfType<Border>().ToDictionary(b=>(string)b.DataContext);
  var visibleGroups=new List<Border>();
  foreach(var group in groups){
   Border shell;
   if(!oldGroups.TryGetValue(group.Key,out shell)){
    var block=new StackPanel();
    block.Children.Add(CreateCoverGroupHeading(group.Key));
    block.Children.Add(new Border{Height=1,Tag="CoverGroupSeparator",DataContext=group.Key,Background=GroupSeparatorColor(group.Key),Visibility=hideGroupSeparators?Visibility.Collapsed:Visibility.Visible,Margin=new Thickness(0,0,16,16)});
    block.Children.Add(new WrapPanel());
    shell=new Border{Child=block,DataContext=group.Key,Margin=new Thickness(0,0,12,12)};
   }
   if(!Equals(shell.Tag,group.Count()))shell.Tag=group.Count();
   UpdateCoverChildren(CoverGroupPanel(shell),group.Select(e=>coverCards[e]));
   visibleGroups.Add(shell);
  }
  UpdateCoverChildren(groupedCards,visibleGroups);
 }
 static WrapPanel CoverGroupPanel(Border group){return (WrapPanel)((StackPanel)group.Child).Children[2];}
 static void UpdateCoverChildren(Panel panel,IEnumerable<UIElement> children){
  var next=children.ToList();
  var included=new HashSet<UIElement>(next);
  for(int i=panel.Children.Count-1;i>=0;i--)
   if(!included.Contains(panel.Children[i]))panel.Children.RemoveAt(i);
  for(int i=0;i<next.Count;i++){
   if(i<panel.Children.Count&&ReferenceEquals(panel.Children[i],next[i]))continue;
   if(ReferenceEquals(VisualTreeHelper.GetParent(next[i]),panel))panel.Children.Remove(next[i]);
   panel.Children.Insert(i,next[i]);
  }
 }
 void FitColumns(){
  if(fittingColumns||table==null||table.ActualWidth<=0)return;
  var grid=table.View as GridView;if(grid==null||grid.Columns.Count!=columnNames.Length)return;
  var scroll=FindScroll(table);
  double available=Math.Max(0,table.ActualWidth-20-(scroll!=null&&scroll.ComputedVerticalScrollBarVisibility==Visibility.Visible?SystemParameters.VerticalScrollBarWidth:0));
  double extra=Math.Max(0,available-columnMinimum.Select((value,index)=>showLastOpened.IsChecked==true||columnNames[index]!="LAST OPENED"?MinimumColumnWidth(index):0).Sum()),savedTotal=columnWeights.Where(pair=>showLastOpened.IsChecked==true||pair.Key!="LAST OPENED").Sum(pair=>pair.Value);double visibleShare=columnShare.Where((value,index)=>showLastOpened.IsChecked==true||columnNames[index]!="LAST OPENED").Sum();
  fittingColumns=true;
  try{foreach(var column in grid.Columns){
   string name=Convert.ToString(column.Header);int original=Array.IndexOf(columnNames,name);if(original<0)continue;if(name=="LAST OPENED"&&showLastOpened.IsChecked!=true){if(column.Width>0)lastOpenedWidth=column.Width;column.Width=0;continue;}
   double width=columnWeights.Count==columnNames.Length&&savedTotal>0?Math.Max(MinimumColumnWidth(original),available*columnWeights[name]/savedTotal):MinimumColumnWidth(original)+extra*columnShare[original]/visibleShare;
   if(Math.Abs(column.Width-width)>.1)column.Width=width;
  }}finally{fittingColumns=false;}
 }
 void RestoreColumns(List<ColumnSetting> saved){rememberedColumns=saved;if(saved==null||table==null)return;var grid=(GridView)table.View;fittingColumns=true;try{int position=0;var seen=new HashSet<string>();foreach(var setting in saved){string key=setting.Header??"";if(!seen.Add(key)||!Finite(setting.Width)||setting.Width<40||setting.Width>4000)continue;var column=grid.Columns.FirstOrDefault(c=>Convert.ToString(c.Header)==key);if(column==null)continue;grid.Columns.Remove(column);grid.Columns.Insert(position++,column);columnWeights[key]=setting.Width;column.Width=setting.Width;}}finally{fittingColumns=false;}}
 internal void UndoDelete(){if(RestoreBatch())return;if(data.LastDeleted==null)return;var before=data.Entries.ToList();var removed=data.LastDeleted;int index=data.LastDeletedIndex;if(data.Entries.Any(e=>e.Id==removed.Id)){UI.Error(this,"This entry is already in the library.");return;}try{data.Entries.Insert(Math.Max(0,Math.Min(index,data.Entries.Count)),removed);data.LastDeleted=null;if(!preview)Store.Save(data);ResetFilters();}catch(Exception ex){data.Entries=before;data.LastDeleted=removed;UI.Error(this,ex.Message);}}
 internal void ExportLibrary(Window owner){var dialog=new Microsoft.Win32.SaveFileDialog{Title="Export library",Filter="Backlauncher library|*.zip",FileName="Backlauncher-library.zip"};if(dialog.ShowDialog(owner)!=true)return;try{LibraryArchive.Export(dialog.FileName,data);MessageBox.Show(owner,"Library and covers exported successfully.","Backlauncher");}catch(Exception ex){UI.Error(owner,ex.Message);}}
 internal void ImportLibrary(Window owner){if(!DismissInline())return;var dialog=new Microsoft.Win32.OpenFileDialog{Title="Import library",Filter="Backlauncher library|*.zip"};if(dialog.ShowDialog(owner)!=true)return;var choice=MessageBox.Show(owner,"Replace the current library?\n\nYes: replace entries.\nNo: merge, keeping existing entries with matching IDs.\nCancel: do not import.\n\nA backup of the previous library is saved automatically.","Import library",MessageBoxButton.YesNoCancel,MessageBoxImage.Question);if(choice==MessageBoxResult.Cancel)return;try{data=LibraryArchive.Import(dialog.FileName,data,choice==MessageBoxResult.Yes);ResetFilters();MessageBox.Show(owner,"Library imported successfully.","Backlauncher");}catch(Exception ex){UI.Error(owner,ex.Message);}}
 static double ValidScale(double value,double minimum,double maximum){return !Finite(value)||value<=0?1:Math.Max(minimum,Math.Min(maximum,value));}
 void SyncEntrySize(){changingSize=true;try{entrySize.Minimum=currentView=="List"?ListMinimum:CoverMinimum;entrySize.Maximum=currentView=="List"?ListMaximum:CoverMaximum;entrySize.Value=currentView=="List"?listScale:coverScale;}finally{changingSize=false;}}
 internal void SetMediaLabels(bool visible){showMediaLabels.IsChecked=visible;}
 internal void SetLastOpenedVisible(bool visible){showLastOpened.IsChecked=visible;}
 void UpdateLastOpened(){
  bool visible=showLastOpened.IsChecked==true;foreach(var card in coverCards.Values)card.SetLastOpenedVisible(visible);if(table!=null)foreach(var row in table.Items.OfType<EntryRow>())row.SetLastOpenedVisible(visible);
  if(table!=null){var column=((GridView)table.View).Columns.FirstOrDefault(c=>Convert.ToString(c.Header)=="LAST OPENED");if(column!=null&&appliedLastVisibility!=visible){if(lastOpenedHeaderStyle==null)lastOpenedHeaderStyle=column.HeaderContainerStyle;var style=new Style(typeof(GridViewColumnHeader),lastOpenedHeaderStyle);style.Setters.Add(new Setter(UIElement.VisibilityProperty,visible?Visibility.Visible:Visibility.Collapsed));column.HeaderContainerStyle=style;appliedLastVisibility=visible;}FitColumns();}
 }
 void UpdateMediaLabels(){
  bool visible=showMediaLabels.IsChecked==true;
  foreach(var card in coverCards.Values){
   card.MediaBadge.Visibility=visible?Visibility.Visible:Visibility.Collapsed;
   if(card.StatusBadge!=null&&coverMediaPosition==coverStatusPosition)card.StatusBadge.Margin=new Thickness(0,visible?4:0,0,0);
  }
  ScheduleSettings();
 }
 void ApplySize(){
  if(table!=null){


   foreach(var row in table.Items.OfType<EntryRow>()){row.SetCoverScale(listScale,listFontScale,listCoverScale);row.SetMediaColors(coloredListMedia);}


   FitColumns();
  }
  if(cards==null)return;
  var panels=new List<WrapPanel>{cards};if(groupedCards!=null)panels.AddRange(groupedCards.Children.OfType<Border>().Select(b=>(WrapPanel)((StackPanel)b.Child).Children[2]));groupedCards.CoverScale=coverScale;groupedCards.CardWidth=CoverFraming.CardWidth+2*coverBorderWidth;groupedCards.CardSpacing=coverHorizontalSpacing;groupedCards.ShareRows=shareGroupRows;
  var transform=new ScaleTransform(coverScale,coverScale);transform.Freeze();
  foreach(var panel in panels)foreach(Border card in panel.Children.OfType<Border>()){var current=card.LayoutTransform as ScaleTransform;if(current==null||current.ScaleX!=coverScale)card.LayoutTransform=transform;card.Width=CoverFraming.CardWidth+2*coverBorderWidth;card.Margin=CoverCardMargin;card.BorderThickness=new Thickness(coverBorderWidth);}
 }
 internal void SetEntrySize(double value){entrySize.Value=value;}internal void SetCloseAfterLaunch(bool value){closeAfterLaunch.IsChecked=value;}
 static ScrollViewer FindScroll(DependencyObject root){if(root==null)return null;var scroll=root as ScrollViewer;if(scroll!=null)return scroll;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){scroll=FindScroll(VisualTreeHelper.GetChild(root,i));if(scroll!=null)return scroll;}return null;}
 internal EntryRow RowFor(string id){return table==null?null:table.Items.OfType<EntryRow>().FirstOrDefault(r=>r.Item.Id==id);}
 internal double ListOffset{get{var scroll=FindScroll(table);return scroll==null?0:scroll.VerticalOffset;}}
 internal void ScrollList(double offset){var scroll=FindScroll(table);if(scroll!=null)scroll.ScrollToVerticalOffset(offset);if(table!=null)table.UpdateLayout();}
 internal void ScrollListWheel(int delta){var scroll=FindScroll(table);if(scroll!=null)scroll.ScrollToVerticalOffset(scroll.VerticalOffset-delta*48.0/120);}
 internal bool AdjustProgress(Entry entry,int delta){
  if(!Logic.CanAdjustProgress(entry,delta))return false;
  int previous=entry.Progress;
  entry.Progress+=delta;
  try{if(!preview)Store.Save(data);}
  catch(Exception ex){entry.Progress=previous;UI.Error(this,"Could not save progress.\n\n"+ex.Message);return false;}
  bool sortedByProgress=displayedSort=="Progress";
  var rows=table==null?null:table.ItemsSource as ObservableCollection<EntryRow>;
  if(rows!=null){
   int index=0;
   while(index<rows.Count&&!ReferenceEquals(rows[index].Item,entry))index++;
   if(index<rows.Count){
    var row=rows[index];
    row.NotifyProgressChanged();
    if(sortedByProgress)MoveProgressRow(rows,index);
   }
  }
  CoverCard card;
  if(coverCards.TryGetValue(entry,out card)){
   card.UpdateDetails(entry);
   if(sortedByProgress)MoveProgressCard(entry,card);
  }
  CommandManager.InvalidateRequerySuggested();
  return true;
 }
 string ProgressGroup(Entry e){switch(Convert.ToString(groupBy.SelectedItem)){case "Media":return e.Media;case "Status":return e.Status;default:return "";}}
 int ProgressPosition(Entry entry,HashSet<Entry> displayed){
  // Use library order for ties, as in a full refresh. Filters pending in the
  // search box take effect at their normal debounce interval.
  return Logic.Query(data.Entries.Where(displayed.Contains),"",Logic.Media,Logic.States,"Progress",sortReversed)
   .TakeWhile(other=>!ReferenceEquals(other,entry)).Count();
 }
 void MoveProgressRow(ObservableCollection<EntryRow> rows,int index){
  var row=rows[index];
  string group=ProgressGroup(row.Item);
  int first=index,last=index;
  while(first>0&&ProgressGroup(rows[first-1].Item)==group)first--;
  while(last+1<rows.Count&&ProgressGroup(rows[last+1].Item)==group)last++;
  var displayed=new HashSet<Entry>();
  for(int i=first;i<=last;i++)displayed.Add(rows[i].Item);
  int destination=first+ProgressPosition(row.Item,displayed);
  if(index==destination)return;
  double offset=ListOffset;
  rows.Move(index,destination);
  for(int i=first;i<=last;i++)rows[i].SetPrevious(i!=first);
  ScrollList(offset);
 }
 void MoveProgressCard(Entry entry,CoverCard card){
  var panel=(WrapPanel)VisualTreeHelper.GetParent(card);
  string group=ProgressGroup(entry);
  var displayed=new HashSet<Entry>(coverCards.Keys.Where(e=>ProgressGroup(e)==group));
  int destination=ProgressPosition(entry,displayed);
  int index=panel.Children.IndexOf(card);
  if(index==destination)return;
  var focused=card.IsKeyboardFocusWithin?Keyboard.FocusedElement:null;
  panel.Children.RemoveAt(index);
  panel.Children.Insert(destination,card);
  var element=focused as UIElement;
  if(element!=null&&element.IsEnabled)element.Focus();
 }
 sealed class CoverCard:Border {
  readonly Entry appearance;
  readonly double fontScale;
  readonly bool twoLines,bulk;
  internal Border MediaBadge,StatusBadge;
  internal TextBlock LastOpenedLabel,ProgressNumber;
  internal StackPanel ProgressLine,InfoPanel;
  internal void SetLastOpenedVisible(bool visible){
   LastOpenedLabel.Visibility=visible?Visibility.Visible:Visibility.Collapsed;
   InfoPanel.Visibility=InfoPanel.Children.OfType<UIElement>().Any(child=>child.Visibility==Visibility.Visible)?Visibility.Visible:Visibility.Collapsed;
  }
  internal Button Increase;
  DateTime? displayedLastOpened;
  int displayedProgress=-1,displayedTotal=-1;
  internal CoverCard(Entry e,double fontScale,bool twoLines,bool bulk){
   appearance=new Entry{Title=e.Title,Media=e.Media,Status=e.Status,Notes=e.Notes,Cover=e.Cover,CoverZoom=e.CoverZoom,CoverX=e.CoverX,CoverY=e.CoverY,Score=e.Score,Target=e.Target};
   this.fontScale=fontScale;this.twoLines=twoLines;this.bulk=bulk;
  }
  protected override AutomationPeer OnCreateAutomationPeer(){return new CoverCardPeer(this);}
  sealed class CoverCardPeer:FrameworkElementAutomationPeer {
   internal CoverCardPeer(CoverCard owner):base(owner){}
   protected override AutomationControlType GetAutomationControlTypeCore(){return AutomationControlType.Group;}
   protected override string GetClassNameCore(){return "CoverCard";}
  }
  internal bool Matches(Entry e,double scale,bool wrap,bool selecting){
   return fontScale==scale&&twoLines==wrap&&bulk==selecting&&appearance.Title==e.Title
    &&appearance.Media==e.Media&&appearance.Status==e.Status&&appearance.Notes==e.Notes
    &&appearance.Cover==e.Cover&&appearance.CoverZoom.Equals(e.CoverZoom)
    &&appearance.CoverX.Equals(e.CoverX)&&appearance.CoverY.Equals(e.CoverY)
    &&appearance.Score==e.Score&&appearance.Target==e.Target;
  }
  internal void UpdateDetails(Entry e){
   if(LastOpenedLabel.Text.Length==0||displayedLastOpened!=e.LastOpened){
    displayedLastOpened=e.LastOpened;
    LastOpenedLabel.Text=e.LastOpened.HasValue?"Opened "+e.LastOpened.Value.ToLocalTime().ToString("dd MMM yyyy · HH:mm"):"Never opened";
   }
   if(ProgressLine==null||(displayedProgress==e.Progress&&displayedTotal==e.Total))return;
   displayedProgress=e.Progress;displayedTotal=e.Total;
   ProgressLine.Visibility=e.Progress>0?Visibility.Visible:Visibility.Collapsed;
   ProgressNumber.Text=e.Progress>0?e.Progress+(e.Total>0?" / "+e.Total:""):"";
   ProgressNumber.ToolTip=Logic.ProgressText(e);
   Increase.IsEnabled=Logic.CanAdjustProgress(e,1);
  }
 }
 CoverCard Card(Entry e) {
  var outer=new CoverCard(e,coverFontScale,twoLineCoverTitles,bulkMode) { Focusable=true, Width=CoverFraming.CardWidth+2*coverBorderWidth, Margin=CoverCardMargin, Background=CoverBackground(), BorderBrush=UI.Line, BorderThickness=new Thickness(coverBorderWidth), CornerRadius=new CornerRadius(4), ClipToBounds=true };
  AutomationProperties.SetName(outer,e.Title);
  KeyboardNavigation.SetTabNavigation(outer,KeyboardNavigationMode.Local);
  outer.GotKeyboardFocus+=(sender,args)=>{if(outer.IsKeyboardFocused)outer.BringIntoView();};
  var stack=new StackPanel(); outer.Child=stack;if(bulkMode){var selection=new CheckBox{Content="Select",IsChecked=bulkSelection.Contains(e.Id)};selection.Checked+=(s,a)=>SelectBulk(e.Id,true);selection.Unchecked+=(s,a)=>SelectBulk(e.Id,false);stack.Children.Add(selection);}
  var cover=new Grid { Height=CoverFraming.CardHeight, Background=UI.Brush(e.Media=="Book"||e.Media=="Manga"?"#343844":"#293A49"), ClipToBounds=true };
  bool titleVisible=CoverDetailVisible(CoverDetailFields.Title);
  bool placeholderAdded=false;
  Action showPlaceholder=()=>{
   if(placeholderAdded)return;
   placeholderAdded=true;
   var placeholder=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(22)};
   var glyph=UI.Icon(Symbol(e.Media),35,false,UI.BlueInk);
   glyph.HorizontalAlignment=HorizontalAlignment.Center;placeholder.Children.Add(glyph);
   if(titleVisible){
    var name=UI.Serif(e.Title,24);
    name.TextAlignment=TextAlignment.Center;name.Margin=new Thickness(0,18,0,0);
    name.MaxHeight=84;name.TextTrimming=TextTrimming.CharacterEllipsis;
    placeholder.Children.Add(name);
    placeholder.Children.Add(new Border{Height=1,Width=35,Background=UI.BlueInk,Margin=new Thickness(0,22,0,0)});
   }
   cover.Children.Insert(0,placeholder);
  };
  if(string.IsNullOrWhiteSpace(e.Cover))showPlaceholder();
  else if(preview){BitmapSource bitmap=null;try{bitmap=CoverFraming.Image(e,CoverFraming.CardWidth,CoverFraming.CardHeight);}catch{}if(bitmap==null)showPlaceholder();else cover.Children.Add(new Image{Source=bitmap,Stretch=Stretch.UniformToFill});}
  else cover.Children.Add(new DeferredCoverImage(e,CoverFraming.CardWidth,CoverFraming.CardHeight,showPlaceholder){Stretch=Stretch.UniformToFill});
  var badge=new Border { Background=UI.MediaColor(e.Media), CornerRadius=new CornerRadius(4), Padding=new Thickness(10,5,10,5) };
  var mediaLabel=UI.Label(e.Media,12,ThemeColors.LabelText(e.Media,true));mediaLabel.FontWeight=FontWeights.SemiBold;badge.Child=mediaLabel;
  badge.Visibility=showMediaLabels.IsChecked==true?Visibility.Visible:Visibility.Collapsed;outer.MediaBadge=badge;
  PlaceCoverLabel(cover,badge,coverMediaPosition);
  if(CoverDetailVisible(CoverDetailFields.Status)&&coverStatusPosition!=CoverLabelPosition.BelowTitle){
   var statusBadge=new Border{Tag="CoverStatusBadge",Background=ThemeColors.StatusBackground(e.Status)??UI.StatusColor(e.Status),
    CornerRadius=new CornerRadius(4),Padding=new Thickness(10,5,10,5),
    Margin=new Thickness(0,coverMediaPosition==coverStatusPosition&&showMediaLabels.IsChecked==true?4:0,0,0),
    Child=UI.Label(e.Status,12,ThemeColors.LabelText(e.Status,false)??UI.Text)};
   outer.StatusBadge=statusBadge;
   PlaceCoverLabel(cover,statusBadge,coverStatusPosition);
  }
  bool direct=launchFromCover&&!bulkMode;
  if(direct){
   var openCover=CoverLink("Open "+e.Title,()=>Launch(e));openCover.Tag="CoverOpenLink";
   cover.Children.Add(openCover);
   if(!titleVisible){
    var editCover=UI.Button("Edit",()=>Edit(e));editCover.Tag="CoverEditFallback";
    AutomationProperties.SetName(editCover,"Edit "+e.Title);
    editCover.HorizontalAlignment=HorizontalAlignment.Center;editCover.VerticalAlignment=VerticalAlignment.Center;
    cover.Children.Add(editCover);
   }
  }else{
   var overlay=new Border { Background=UI.Brush("#C011141D"), Opacity=0 }; var buttons=new StackPanel { VerticalAlignment=VerticalAlignment.Center, HorizontalAlignment=HorizontalAlignment.Center };
   var play=UI.Button("Open",()=>Launch(e),true);var playContent=new StackPanel{Orientation=Orientation.Horizontal};var playIcon=UI.Icon("M 0,0 L 8,5 0,10 Z",10,true,UI.AccentButtonText);playIcon.Margin=new Thickness(0,0,7,0);playContent.Children.Add(playIcon);playContent.Children.Add(UI.Label("Open",14,UI.AccentButtonText));play.Content=playContent;AutomationProperties.SetName(play,"Open "+e.Title); play.Width=140; play.Margin=new Thickness(0,0,0,10); play.ToolTip=string.IsNullOrWhiteSpace(e.Target)?"Set a launch target in Edit":e.Target;
   var edit=UI.Button("Edit",()=>Edit(e)); AutomationProperties.SetName(edit,"Edit "+e.Title); edit.Width=140; edit.Margin=new Thickness(0); buttons.Children.Add(play); buttons.Children.Add(edit); overlay.Child=buttons; cover.Children.Add(overlay);
   outer.MouseEnter+=(s,a)=>overlay.Opacity=1; outer.MouseLeave+=(s,a)=> { if(!outer.IsKeyboardFocusWithin) overlay.Opacity=0; }; outer.IsKeyboardFocusWithinChanged+=(s,a)=>overlay.Opacity=outer.IsKeyboardFocusWithin||outer.IsMouseOver?1:0;
  }
  stack.Children.Add(cover);
  var info=new StackPanel{Margin=new Thickness(14,13,14,titleVisible&&twoLineCoverTitles?21:15)};
  outer.InfoPanel=info;
  bool showNotes=CoverDetailVisible(CoverDetailFields.Notes)&&!string.IsNullOrWhiteSpace(e.Notes);
  if(titleVisible||showNotes){
   var titleLine=new Grid{Tag="CoverTitleArea"};
   titleLine.ColumnDefinitions.Add(new ColumnDefinition());
   titleLine.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
   if(titleVisible&&twoLineCoverTitles)titleLine.Height=44*coverFontScale;
   if(showNotes){
    var noteIcon=UI.NotesIndicator(e.Notes);noteIcon.Margin=new Thickness(4,0,0,0);
    noteIcon.VerticalAlignment=VerticalAlignment.Top;noteIcon.HorizontalAlignment=HorizontalAlignment.Right;
    Grid.SetColumn(noteIcon,1);titleLine.Children.Add(noteIcon);
   }
   if(titleVisible){
    var title=UI.Serif(e.Title,17);title.Foreground=UI.Brush("EntryTitle");
    if(twoLineCoverTitles){
     title.TextWrapping=TextWrapping.Wrap;title.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
     title.LineHeight=22*coverFontScale;title.MaxHeight=44*coverFontScale;
    }else title.TextWrapping=TextWrapping.NoWrap;
    title.VerticalAlignment=VerticalAlignment.Center;title.TextTrimming=TextTrimming.CharacterEllipsis;title.ToolTip=e.Title;
    if(direct){
     var editTitle=CoverLink("Edit "+e.Title,()=>Edit(e));editTitle.Tag="CoverTitleLink";editTitle.Content=title;
     titleLine.Children.Add(editTitle);
    }else titleLine.Children.Add(title);
   }
   info.Children.Add(titleLine);
  }
  if(CoverDetailVisible(CoverDetailFields.Status)&&coverStatusPosition==CoverLabelPosition.BelowTitle){
   var status=UI.Label(e.Status,12,UI.StatusColor(e.Status));status.Margin=new Thickness(0,9,0,7);info.Children.Add(status);
  }

  var details=new DockPanel{MinHeight=28,LastChildFill=true};
  if(CoverDetailVisible(CoverDetailFields.Score)&&e.Score.HasValue){var score=UI.ScoreDisplay(e.Score.Value,11);score.HorizontalAlignment=HorizontalAlignment.Right;score.VerticalAlignment=VerticalAlignment.Center;score.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(score,Dock.Right);details.Children.Add(score);}
  if(CoverDetailVisible(CoverDetailFields.Progress)&&Logic.HasQuickProgress(e.Media)){
   var line=new StackPanel{Orientation=Orientation.Horizontal,MinHeight=28};
   var number=UI.Label("",12,UI.Text);number.MinWidth=20;number.MaxWidth=74;number.VerticalAlignment=VerticalAlignment.Center;number.TextWrapping=TextWrapping.NoWrap;number.TextTrimming=TextTrimming.CharacterEllipsis;line.Children.Add(number);
   var plus=UI.Button("+",()=>AdjustProgress(e,1));plus.Background=Brushes.Transparent;plus.Width=25;plus.Height=27;plus.Padding=new Thickness(0);plus.Margin=new Thickness(3,0,7,0);plus.ToolTip="Increase by one";
   AutomationProperties.SetName(plus,"Increase progress for "+e.Title);
   if(Logic.ShowQuickProgress(e))line.Children.Add(plus);
   details.Children.Add(line);
   outer.ProgressLine=line;outer.ProgressNumber=number;outer.Increase=plus;
  }
  if(details.Children.Count==0&&CoverDetailVisible(CoverDetailFields.Progress|CoverDetailFields.Score))details.Children.Add(new Border());
  if(details.Children.Count>0)info.Children.Add(details);
  var last=UI.Label("",10,UI.Muted);last.Margin=new Thickness(0,9,0,0);
  outer.LastOpenedLabel=last;info.Children.Add(last);stack.Children.Add(info);
  outer.SetLastOpenedVisible(showLastOpened.IsChecked==true);
  outer.UpdateDetails(e);
  ScaleCardText(outer,coverFontScale);return outer;
 }
 string Symbol(string m) { switch(m) { case "Game":return "M 2,5 L 18,5 22,17 17,17 14,13 6,13 3,17 0,17 Z M 5,8 L 5,12 M 3,10 L 7,10 M 15,9 L 16,9 M 18,11 L 19,11"; case "Book":case "Manga":case "Visual novel":return "M 1,1 L 18,1 18,20 1,20 Z M 5,1 L 5,20 M 8,6 L 15,6 M 8,10 L 15,10"; case "Movie":case "TV series":return "M 1,1 L 17,10 1,19 Z"; default:return "M 10,0 L 20,10 10,20 0,10 Z"; } }
 void Edit(Entry entry) {
  if(preview) return;if(!DismissInline())return;
  Entry seed=entry;string initialCover=null;if(entry==null){var picker=new CoverPicker("","",false,true){Owner=this};if(picker.ShowDialog()!=true)return;seed=picker.SelectedEntry;initialCover=picker.IsDownloaded?picker.SelectedPath:null;}
  var editor=new Editor(seed,showLastOpened.IsChecked==true,entry==null,this) { Owner=this };editor.RegisterInitialCover(initialCover);if(entry!=null&&inlineEditorEnabled){ShowInline(editor,entry);return;} if(editor.ShowDialog()!=true) { editor.CleanupDownloads(false); return; }CommitEditor(editor,entry);
 }
 bool CommitEditor(Editor editor,Entry entry){
  var before=data.Entries.ToList();var previousDeleted=data.LastDeleted;var previousBatch=data.DeletedBatch;int previousIndex=data.LastDeletedIndex;
  bool saved=false;
  try {
   if(editor.Deleted){data.DeletedBatch=null;data.LastDeleted=entry.Clone();data.LastDeletedIndex=data.Entries.IndexOf(entry);data.Entries.Remove(entry);}
   else { var item=editor.Result; item.Cover=Store.ImportCover(item.Cover); if(entry!=null) data.Entries[data.Entries.IndexOf(entry)]=item; else data.Entries.Add(item); }
   Store.Save(data); saved=true;
   if(!editor.Deleted&&editor.Result.TargetType=="RetroArch"&&(retroArchPath!=editor.Result.Target||retroLastCore!=editor.Result.RetroCore)){
    retroArchPath=editor.Result.Target;retroLastCore=editor.Result.RetroCore;TrySaveSettings(true);
   }
   Refresh(false);
  } catch(Exception ex) { data.Entries=before;data.LastDeleted=previousDeleted;data.DeletedBatch=previousBatch;data.LastDeletedIndex=previousIndex; UI.Error(this,"Could not save changes. Your previous library is still intact.\n\n"+ex.Message); }
  finally { if(inlineEditor!=editor)editor.CleanupDownloads(saved); }return saved;
 }
 internal void Launch(Entry e) {
  if(preview) return;
  try { var p=Logic.LaunchInfo(e); Process.Start(p); }
  catch(Exception ex) { UI.Error(this,"Could not launch this entry.\n\n"+ex.Message+(e.TargetType=="Playlist"?"\n\nChoose a player that supports M3U8 playlists in Edit > Launch options, or associate .m3u8 files with that player in Windows.":"")); return; }
  DateTime? previous=e.LastOpened; e.LastOpened=DateTime.UtcNow;
  try { Store.Save(data); } catch(Exception ex) { e.LastOpened=previous; UI.Error(this,"The target was launched, but the last opened time could not be saved. Backlauncher will stay open.\n\n"+ex.Message); return; }
  if(closeAfterLaunch.IsChecked==true){launching=true;Close();}else{Refresh();TrySaveSettings(false);}
 }
}
public class AboutWindow : Window {
 public AboutWindow(){OptionsContent.Build(this);}
 static byte[] ReadRepository(){using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Backlauncher.Repository"))using(var memory=new MemoryStream()){stream.CopyTo(memory);return memory.ToArray();}}
}
public partial class Editor : Window {
 Entry original; public Entry Result; public bool Deleted;
 readonly List<string> downloadedCovers=new List<string>();
 Button steamSearch;TextBlock steamSelectionInfo;
 double coverZoom,coverX,coverY;
 TextBox retroGame;ComboBox retroCore;StackPanel retroFields;TextBlock targetLabel;
 TextBox title,progress,total,rating,notes,target,args,working; ComboBox media,state,type; DatePicker start,end; string coverPath; Image coverPreview; TextBlock unit; StackPanel executableFields,progressFields;Grid dates;FrameworkElement startFields; Button browse; bool existing;
 readonly MainWindow settingsOwner;
 ViewSettings standaloneDefaults;
 System.Windows.Threading.DispatcherTimer coresTimer;
 string requestedCoreFolder;
 bool coreScanPending,coreScanClosed,updatingCoreChoices;
 public Editor(Entry entry,bool showLastOpened=true,bool isNew=false):this(entry,showLastOpened,isNew,null){}
 internal Editor(Entry entry,bool showLastOpened,bool isNew,MainWindow settingsOwner) {
  this.settingsOwner=settingsOwner;
  Closed+=(sender,eventArgs)=>{coreScanClosed=true;if(coresTimer!=null)coresTimer.Stop();};
  UI.ConfigureWindow(this);Background=UI.Brush("EditorBackground");
  existing=entry!=null&&!isNew; original=entry==null?new Entry():entry.Clone(); coverPath=original.Cover;coverZoom=original.CoverZoom;coverX=original.CoverX;coverY=original.CoverY;
  string editorTitle=existing?"Edit entry":"New entry";Title="Backlauncher · "+editorTitle; Width=740; Height=950; MinWidth=400; MinHeight=500; WindowStartupLocation=WindowStartupLocation.CenterOwner;UI.FitContentHeight(this);
  var root=new DockPanel { Margin=new Thickness(25,20,25,20) }; Content=root;
  var h=UI.Serif(editorTitle,26); h.Margin=new Thickness(0,0,0,12); DockPanel.SetDock(h,Dock.Top); root.Children.Add(h);
  var actions=new WrapPanel { Margin=new Thickness(0,18,0,0), HorizontalAlignment=HorizontalAlignment.Right }; var right=new StackPanel { Orientation=Orientation.Horizontal, HorizontalAlignment=HorizontalAlignment.Right }; right.Children.Add(UI.Button("Cancel",()=> { Complete(false); })); var save=UI.Button("Save entry",Save,true); save.IsDefault=true; right.Children.Add(save); DockPanel.SetDock(right,Dock.Right); actions.Children.Add(right);
  if(existing) actions.Children.Add(UI.DangerButton("Delete",()=> { if(MessageBox.Show(DialogHost,"Remove “"+original.Title+"” from your library?","Delete entry",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes) { Deleted=true; Complete(true); } })); DockPanel.SetDock(actions,Dock.Bottom); root.Children.Add(actions);
  var fields=new StackPanel { Margin=new Thickness(0,0,12,0) }; root.Children.Add(new ScrollViewer { Content=fields, HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled, VerticalScrollBarVisibility=ScrollBarVisibility.Auto });
  title=Field(fields,"Title",original.Title);
  var row=new Grid(); row.ColumnDefinitions.Add(new ColumnDefinition()); row.ColumnDefinitions.Add(new ColumnDefinition());
  var left=new StackPanel(); var rightP=new StackPanel(); Grid.SetColumn(rightP,1); row.Children.Add(left); row.Children.Add(rightP);
  media=UI.Combo(Logic.Media,original.Media); state=UI.Combo(Logic.States,original.Status); Add(left,"Media",media); Add(rightP,"Status",state); fields.Children.Add(row);InteractionStyles.AdaptColumns(row,360);
  var cr=new DockPanel { Margin=new Thickness(0,12,0,8) }; coverPreview=new Image { Width=80,Height=105,Stretch=Stretch.UniformToFill, Margin=new Thickness(0,0,16,0) }; UpdateCover(); DockPanel.SetDock(coverPreview,Dock.Left); cr.Children.Add(coverPreview); var cp=new StackPanel { VerticalAlignment=VerticalAlignment.Center }; cp.Children.Add(UI.Label("Cover",13,UI.Text)); var cb=new WrapPanel { Margin=new Thickness(0,8,0,5) }; cb.Children.Add(UI.Button("Choose image…",PickCover));  cb.Children.Add(UI.Button("Remove",()=> { coverPath=null; ResetFraming();UpdateCover(); })); cp.Children.Add(cb); cr.Children.Add(cp); fields.Children.Add(cr);
  progressFields=new StackPanel(); fields.Children.Add(progressFields); unit=UI.Label(Logic.Unit(original.Media),13,UI.Text); unit.Margin=new Thickness(0,10,0,6); progressFields.Children.Add(unit);
  var pr=new Grid(); pr.ColumnDefinitions.Add(new ColumnDefinition()); pr.ColumnDefinitions.Add(new ColumnDefinition()); var a=new StackPanel { Margin=new Thickness(0,0,12,0) }; var b=new StackPanel(); Grid.SetColumn(b,1); pr.Children.Add(a); pr.Children.Add(b); progress=Field(a,"Current",original.Progress.ToString()); total=Field(b,"Total (0 = unknown)",original.Total.ToString()); progressFields.Children.Add(pr);InteractionStyles.AdaptColumns(pr,300); media.SelectionChanged+=(s,e)=>UpdateProgress(); UpdateProgress();
  dates=new Grid(); dates.ColumnDefinitions.Add(new ColumnDefinition()); dates.ColumnDefinitions.Add(new ColumnDefinition()); dates.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(0.8,GridUnitType.Star)});var ds=new StackPanel { Margin=new Thickness(0,0,12,0) }; var de=new StackPanel{Margin=new Thickness(0,0,12,0)};var dr=new StackPanel();Grid.SetColumn(dr,2);dates.Children.Add(dr); Grid.SetColumn(de,1); dates.Children.Add(ds); dates.Children.Add(de); start=new DatePicker { SelectedDate=original.Start, Language=System.Windows.Markup.XmlLanguage.GetLanguage("en-GB") }; end=new DatePicker { SelectedDate=original.End, Language=System.Windows.Markup.XmlLanguage.GetLanguage("en-GB") }; UI.CalendarField(start);UI.CalendarField(end);startFields=ds;Add(ds,"Start date",start); Add(de,"End date",end);rating=Field(dr,"Score",original.Score.HasValue?original.Score.Value.ToString():"");rating.ToolTip="Optional score from 0 to 10";dr.Children.Remove(rating);var scoreInput=new DockPanel();var scoreStar=UI.Icon(UI.StarGlyph,14,true,UI.Accent);scoreStar.Margin=new Thickness(0,0,8,0);DockPanel.SetDock(scoreStar,Dock.Left);scoreInput.Children.Add(scoreStar);scoreInput.Children.Add(rating);dr.Children.Add(scoreInput);fields.Children.Add(dates);UpdateProgress();
  string previousState=original.Status;DateTime? beforeAutomaticEnd=null;DateTime automaticDate=DateTime.Today;bool automaticEnd=false;state.SelectionChanged+=(s,e)=>{string current=(string)state.SelectedItem;if(current=="Completed"&&previousState!="Completed"){beforeAutomaticEnd=end.SelectedDate;automaticDate=DateTime.Today;end.SelectedDate=automaticDate;automaticEnd=true;}else if(current!="Completed"&&previousState=="Completed"&&automaticEnd){if(end.SelectedDate==automaticDate)end.SelectedDate=beforeAutomaticEnd;automaticEnd=false;}previousState=current;};
  notes=Field(fields,"Notes",original.Notes); notes.AcceptsReturn=true; notes.TextWrapping=TextWrapping.Wrap; notes.Height=65; notes.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  var heading=UI.Serif("Launch options",21); heading.Margin=new Thickness(0,18,0,4); fields.Children.Add(heading);
  type=UI.Combo(new[]{"Web link","Program or file","Playlist","RetroArch","Steam"},original.TargetType); Add(fields,"Target type",type); targetLabel=UI.Label("Web link or path to .exe",13,UI.Text);targetLabel.Margin=new Thickness(0,10,0,5);fields.Children.Add(targetLabel);target=new TextBox{Text=original.Target??""};targetRow=new DockPanel();steamSearch=UI.Button("Search Steam…",SearchSteam);steamSearch.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(steamSearch,Dock.Right);targetRow.Children.Add(steamSearch);targetRow.Children.Add(target);fields.Children.Add(targetRow);steamSelectionInfo=UI.Label("",12,UI.Muted);steamSelectionInfo.Margin=new Thickness(0,6,0,0);fields.Children.Add(steamSelectionInfo); target.ToolTip="Example: https://… or C:\\Games\\My game\\game.exe"; browse=UI.Button("Select file…",PickTarget); browse.HorizontalAlignment=HorizontalAlignment.Left; browse.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(browse,Dock.Right);targetRow.Children.Insert(0,browse);
  BuildPlaylistFields(fields);
  executableFields=new StackPanel(); args=Field(executableFields,"Arguments (optional)",original.Arguments); args.ToolTip="Example: --fullscreen or a path in quotes. Do not include the executable path here."; working=Field(executableFields,"Working directory (optional)",original.WorkingDirectory); fields.Children.Add(executableFields);
  retroFields=new StackPanel();fields.Children.Add(retroFields);retroGame=Field(retroFields,"Game file",original.RetroGame);InlineBrowse(retroFields,retroGame,UI.Button("Select game…",()=>{var dialog=new Microsoft.Win32.OpenFileDialog{Title="Select game file",Filter="All files|*.*"};if(dialog.ShowDialog(DialogHost)==true)retroGame.Text=dialog.FileName;}));retroCore=new ComboBox{MinHeight=38,Margin=new Thickness(0,0,0,8)};Add(retroFields,"Installed core",retroCore);InlineBrowse(retroFields,retroCore,UI.Button("Select core…",()=>{var dialog=new Microsoft.Win32.OpenFileDialog{Title="Select RetroArch core",Filter="RetroArch core|*.dll"};if(dialog.ShowDialog(DialogHost)==true)SelectCore(dialog.FileName);}));retroFields.Children.Add(UI.Label("Cores are read from the cores folder beside retroarch.exe. You can also select a core from another folder. Launch arguments are generated automatically.",12,UI.Muted));target.TextChanged+=(sender,eventArgs)=>{if((string)type.SelectedItem=="RetroArch")LoadCores();};SelectCore(original.RetroCore);
  if(showLastOpened)fields.Children.Add(UI.Label("Last opened: "+(original.LastOpened.HasValue?original.LastOpened.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss"):"never"),12,UI.Muted)); type.SelectionChanged+=(s,e)=>UpdateType(); UpdateType();
  KeyDown+=(s,e)=> { if(e.Key==Key.Escape) Complete(false); }; Loaded+=(s,e)=>title.Focus();InitializeResponsiveEditor(root);
 }
 void InlineBrowse(Panel parent,Control field,Button button){int index=parent.Children.IndexOf(field);parent.Children.Remove(field);var row=new DockPanel();button.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);row.Children.Add(field);parent.Children.Insert(index,row);}
 void Add(Panel parent,string label,Control c) { var t=UI.Label(label,13,UI.Text); t.Margin=new Thickness(0,10,0,5); parent.Children.Add(t); parent.Children.Add(c); }
 TextBox Field(Panel parent,string label,string value) { var t=new TextBox { Text=value??"" }; Add(parent,label,t); return t; }
 void UpdateProgress() { string kind=(string)media.SelectedItem; unit.Text=Logic.Unit(kind); progressFields.Visibility=Logic.HasProgress(kind)?Visibility.Visible:Visibility.Collapsed;if(startFields!=null){startFields.Visibility=kind=="Movie"?Visibility.Collapsed:Visibility.Visible;LayoutDateFields();}if(IsLoaded)UI.FitHeightNow(this); }
 internal void SetMedia(string value) { media.SelectedItem=value; }
 internal void SetStatus(string value){state.SelectedItem=value;}
 internal DateTime? EndDate{get{return end.SelectedDate;}set{end.SelectedDate=value;}}
 internal bool ProgressVisible { get { return progressFields.Visibility==Visibility.Visible; } }
 void UpdateType() {UpdatePlaylistVisibility();bool retro=(string)type.SelectedItem=="RetroArch",exe=(string)type.SelectedItem=="Program or file";executableFields.Visibility=exe?Visibility.Visible:Visibility.Collapsed;browse.Visibility=exe||retro?Visibility.Visible:Visibility.Collapsed;browse.Content=retro?"Select .exe…":"Select file…";retroFields.Visibility=retro?Visibility.Visible:Visibility.Collapsed;bool steam=(string)type.SelectedItem=="Steam";steamSearch.Visibility=steam?Visibility.Visible:Visibility.Collapsed;steamSelectionInfo.Visibility=steam?Visibility.Visible:Visibility.Collapsed;targetLabel.Text=steam?"Steam App ID":retro?"RetroArch executable":exe?"Program or file":"Web link";target.ToolTip=steam?"The numeric game ID, for example 570. Steam handles launching the game.":exe?"Full path to an application or a file. Documents open with the default Windows app.":"Web address";if(retro){if(settingsOwner==null&&standaloneDefaults==null)standaloneDefaults=OptionsStore.Load();if(string.IsNullOrWhiteSpace(target.Text))target.Text=(settingsOwner==null?standaloneDefaults.RetroArchPath:settingsOwner.retroArchPath)??"";LoadCores();if(retroCore.SelectedItem==null)SelectCore(settingsOwner==null?standaloneDefaults.RetroLastCore:settingsOwner.retroLastCore);}else if(coresTimer!=null){coresTimer.Stop();requestedCoreFolder=null;}if(IsLoaded)UI.FitHeightNow(this);}
 void SearchSteam(){var dialog=new SteamSearchWindow(title.Text){Owner=DialogHost};if(dialog.ShowDialog()==true)ApplySteamSelection(dialog.SelectedGame);}
 internal void ApplySteamSelection(CoverResult game){if(game==null||!SteamIds.ValidId(game.AppId))throw new InvalidOperationException("Invalid Steam selection.");type.SelectedItem="Steam";target.Text=game.AppId;steamSelectionInfo.Text="Steam App ID selected. Save the entry to keep it.";}
 void SelectCore(string path){if(string.IsNullOrWhiteSpace(path))return;if(!retroCore.Items.Contains(path))retroCore.Items.Add(path);retroCore.SelectedItem=path;}
 void LoadCores(){
  string folder=null;
  try{
   string executable=Environment.ExpandEnvironmentVariables(target.Text.Trim().Trim('"'));
   string directory=Path.GetDirectoryName(executable);
   if(!string.IsNullOrEmpty(directory))folder=Path.Combine(directory,"cores");
  }catch(ArgumentException){}catch(PathTooLongException){}
  if(string.Equals(folder,requestedCoreFolder,StringComparison.OrdinalIgnoreCase))return;
  requestedCoreFolder=folder;
  ApplyCoreChoices(new string[0]);
  if(coresTimer==null){
   coresTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
   coresTimer.Tick+=(sender,args)=>{coresTimer.Stop();StartCoreScan();};
  }
  coresTimer.Stop();
  if(folder!=null)coresTimer.Start();
 }
 void StartCoreScan(){
  if(coreScanPending||coreScanClosed||requestedCoreFolder==null)return;
  coreScanPending=true;
  ScanCores(new WeakReference(this),requestedCoreFolder);
 }
 static async void ScanCores(WeakReference owner,string folder){
  var found=await System.Threading.Tasks.Task.Run(()=>ReadCores(folder));
  var editor=owner.Target as Editor;
  if(editor==null||editor.coreScanClosed)return;
  editor.coreScanPending=false;
  if(string.Equals(editor.requestedCoreFolder,folder,StringComparison.OrdinalIgnoreCase))editor.ApplyCoreChoices(found);
  else if(!editor.coresTimer.IsEnabled)editor.StartCoreScan();
 }
 static string[] ReadCores(string folder){
  try{return Directory.GetFiles(folder,"*_libretro.dll").OrderBy(file=>file).ToArray();}
  catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(System.Security.SecurityException){}catch(NotSupportedException){}
  return new string[0];
 }
 void ApplyCoreChoices(string[] paths){
  var selected=retroCore.SelectedItem as string;
  updatingCoreChoices=true;
  try{
   retroCore.Items.Clear();
   foreach(string path in paths)retroCore.Items.Add(path);
   SelectCore(selected);
  }finally{updatingCoreChoices=false;}
 }
 internal void SetRetroArch(string exe,string core,string game){type.SelectedItem="RetroArch";target.Text=exe;SelectCore(core);retroGame.Text=game;}
 void ResetFraming(){coverZoom=1;coverX=coverY=.5;}
 internal void SetCoverFraming(double zoom,double x,double y){coverZoom=CoverFraming.Clamp(zoom,1,4,1);coverX=CoverFraming.Clamp(x,0,1,.5);coverY=CoverFraming.Clamp(y,0,1,.5);UpdateCover();}
 void UpdateCover() { if(form!=null&&form.IsLoaded)dirty=true;try { coverPreview.Source=CoverFraming.Image(new Entry{Cover=coverPath,CoverZoom=coverZoom,CoverX=coverX,CoverY=coverY},80,105); } catch { coverPreview.Source=null; } }
 void AdjustCover(){try{var dialog=new CoverFramingWindow(coverPath,coverZoom,coverX,coverY){Owner=DialogHost};if(dialog.ShowDialog()==true)SetCoverFraming(dialog.SelectedZoom,dialog.SelectedX,dialog.SelectedY);}catch(Exception ex){UI.Error(DialogHost,"Could not adjust the cover.\n\n"+ex.Message);}}
 internal void ChooseCover(string path,bool downloaded){coverPath=path;ResetFraming();UpdateCover();if(downloaded)downloadedCovers.Add(path);AdjustCover();}
 void PickCover() { try { var d=new CoverPicker(title.Text,(string)media.SelectedItem) { Owner=DialogHost }; if(d.ShowDialog()==true)ChooseCover(d.SelectedPath,d.IsDownloaded); } catch(Exception ex) { UI.Error(DialogHost,"Could not open the cover picker.\n\n"+ex.Message); } }
 internal void CleanupDownloads(bool saved) { foreach(string path in downloadedCovers) if(!saved || Result==null || string.IsNullOrWhiteSpace(Result.Cover) || !string.Equals(Path.GetFullPath(path),Path.GetFullPath(Store.ResolveCover(Result.Cover)),StringComparison.OrdinalIgnoreCase)) try { File.Delete(path); } catch {} }
 void PickTarget() {bool retro=(string)type.SelectedItem=="RetroArch"; var d=new Microsoft.Win32.OpenFileDialog { Title=retro?"Select RetroArch executable":"Select program or file",Filter=retro?"Windows programs|*.exe":"All files|*.*|Programs|*.exe|PDF documents|*.pdf|eBooks|*.epub;*.mobi;*.azw3|Text files|*.txt" }; if(d.ShowDialog(DialogHost)==true) target.Text=d.FileName; }
 internal void Save() {
  int p=original.Progress,t=original.Total; double r; if(Logic.HasProgress((string)media.SelectedItem) && (!int.TryParse(progress.Text,out p)||!int.TryParse(total.Text,out t))) { UI.Error(DialogHost,"Enter whole numbers for progress and total."); return; }
  double? score=null; if(!string.IsNullOrWhiteSpace(rating.Text)) { if(!double.TryParse(rating.Text.Replace(',','.'),NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out r)) { UI.Error(DialogHost,"Enter a score between 0 and 10."); return; } score=r; }
  var e=original.Clone(); e.Title=title.Text.Trim(); e.Media=(string)media.SelectedItem; e.Status=(string)state.SelectedItem; e.Progress=p; e.Total=t; e.Start=start.SelectedDate; e.End=end.SelectedDate; e.Score=score; e.Notes=notes.Text; e.Cover=coverPath;e.CoverZoom=coverZoom;e.CoverX=coverX;e.CoverY=coverY; e.TargetType=(string)type.SelectedItem; e.Target=target.Text.Trim(); e.Arguments=args.Text; e.WorkingDirectory=working.Text.Trim();e.RetroCore=Convert.ToString(retroCore.SelectedItem);e.RetroGame=retroGame.Text.Trim();if(e.TargetType=="RetroArch"){e.WorkingDirectory="";e.Arguments="";}
  e.PlaylistFiles=new List<string>(playlistFiles);e.PlaylistPlayer=playlistPlayer.Text.Trim();
  string error=Logic.Validate(e); if(error!=null) { UI.Error(DialogHost,error); return; }
  if(!string.IsNullOrWhiteSpace(e.Target) && (e.TargetType=="Program or file"||e.TargetType=="RetroArch")) { try { Logic.LaunchInfo(e); } catch(Exception ex) { UI.Error(DialogHost,ex.Message); return; } }
  if(e.TargetType=="RetroArch"&&settingsOwner==null){try{var settings=OptionsStore.Load();settings.RetroArchPath=e.Target;settings.RetroLastCore=e.RetroCore;OptionsStore.Save(settings);}catch(Exception ex){UI.Error(DialogHost,"Could not remember RetroArch defaults.\n\n"+ex.Message);}}Result=e; Complete(true);
 }
}
public static class Program {
 [STAThread] public static int Main(string[] args) {
  if(args.Length>1 && args[0]=="--marker") { File.WriteAllText(args[1],"Executable launched successfully"); return 0; }
  if(args.Length>0 && args[0]=="--self-test") return Test.Run(args.Length>1?args[1]:Path.Combine(Path.GetTempPath(),"BacklauncherTest"));
  System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.GetCultureInfo("en-GB");System.Threading.Thread.CurrentThread.CurrentUICulture=CultureInfo.GetCultureInfo("en-GB");FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("en-GB")));var app=new Application(); UI.InstallStyles(app);InteractionStyles.Install(app);
  if(args.Length>1 && args[0]=="--resize-test")return MainWindow.ResizeTrialTest(args[1]);
  if(args.Length>1 && args[0]=="--refinements-test")return MainWindow.RefinementsTest(args[1]);
  if(args.Length>1 && args[0]=="--interaction-test")return MainWindow.InteractionTest(args[1]);
  if(args.Length>1 && args[0]=="--final-regression-test")return MainWindow.FinalRegression(args[1]);
  if(args.Length>1 && args[0]=="--review-test")return ReviewTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--custom-background-test")return MainWindow.CustomBackgroundTest(args[1]);
  if(args.Length>1 && args[0]=="--settings-extras-test")return MainWindow.SettingsExtrasTest(args[1]);
  if(args.Length>1 && args[0]=="--entry-search-test")return EntrySearchTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--font-test")return FontsContent.Test(args[1]);
  if(args.Length>1 && args[0]=="--colors-test")return ColorsContent.Test(args[1]);
  if(args.Length>1 && args[0]=="--playlist-test")return PlaylistTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--media-options-test")return MediaOptionsTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--entry-ui-test")return EntryUiTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--optimization-test")return OptimizationTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--grouping-test")return GroupingTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--window-bounds-test")return WindowBounds.Test(args[1]);
  if(args.Length>1 && args[0]=="--framing-test")return CoverFramingTests.Run(args[1]);
  if(args.Length>2 && args[0]=="--preview-framing"){Capture(new CoverFramingWindow(args[2],1,.5,.5),args[1]);return 0;}
  if(args.Length>1 && args[0]=="--options-ui-test")return MainWindow.OptionsTest(args[1]);
  if(args.Length>1 && args[0]=="--steam-search-test")return SteamSearchWindow.Test(args[1],args.Length>2?args[2]:null);
  if(args.Length>1 && args[0]=="--preview-steam-search"){var picker=new SteamSearchWindow("The King of Fighters 98",false);if(args.Length>2)picker.Populate(CoverCatalog.Parse("Steam",File.ReadAllText(args[2])),false);Capture(picker,args[1]);return 0;}
  if(args.Length>1 && args[0]=="--portable-test")return PortableData.Test(args[1]);
  if(args.Length>1 && args[0]=="--game-cache-test")return GameCacheTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--game-cache-probe")return GameCacheTests.Probe(args[1]);
  if(args.Length>1 && args[0]=="--game-live-test")return GameCovers.LiveTest(args[1]);
  if(args.Length>1 && args[0]=="--game-catalog-test")return GameCovers.Test(args[1]);
  if(args.Length>1 && args[0]=="--release-test")return ReleaseTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--launch-options-test")return FeatureTests.RunLaunchOptions(args[1]);
  if(args.Length>1 && args[0]=="--preview-retro"){var retroPreview=new Editor(new Entry{Title="Super Mario World",Media="Game",TargetType="RetroArch",Target="C:\\RetroArch\\retroarch.exe",RetroCore="C:\\RetroArch\\cores\\snes9x_libretro.dll",RetroGame="D:\\ROMs\\Super Mario World.sfc"});retroPreview.Loaded+=(sender,eventArgs)=>{var scroll=FindEditorScroll(retroPreview);if(scroll!=null)scroll.ScrollToEnd();};Capture(retroPreview,args[1]);return 0;}
  if(args.Length>1 && args[0]=="--preview-about"){Capture(new AboutWindow(),args[1]);return 0;}
  if(args.Length>1 && args[0]=="--preview-empty"){Capture(new MainWindow(new Library(),true),args[1]);return 0;}
  if(args.Length>1 && args[0]=="--ui-test") return Test.RunUI(args[1]);
  if(args.Length>1 && args[0]=="--feature-test")return FeatureTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--cover-test") return CoverTests.Run(args[1]);
  if(args.Length>1 && args[0]=="--catalog-test") return CoverTests.RunCatalog(args[1]);
  if(args.Length>1 && args[0]=="--preview-cover") { var picker=new CoverPicker("Frieren","Anime",false); if(args.Length>2) { var results=new List<CoverResult>(); foreach(var pair in new[]{new[]{"anilist",CoverCatalog.Providers[1],"anime"},new[]{"steam",CoverCatalog.Providers[3],"steam"},new[]{"books",CoverCatalog.Providers[4],"book"},new[]{"tvmaze",CoverCatalog.Providers[5],"tv"},new[]{"vndb",CoverCatalog.Providers[6],"vn"},new[]{"wikipedia",CoverCatalog.Providers[7],"film"}}) { var item=CoverCatalog.Parse(pair[1],File.ReadAllText(Path.Combine(args[2],pair[0]+".json"))).FirstOrDefault(); if(item!=null) { item.Thumbnail=Path.Combine(args[2],pair[2]+"-cover.jpg"); results.Add(item); } } picker.Populate(results,false).GetAwaiter().GetResult(); } Capture(picker,args[1]); return 0; }
  if(args.Length>1 && args[0]=="--integration-test") {
   Store.Root=args[1]; Directory.CreateDirectory(Store.Root);
   var lib=new Library(); var e=new Entry { Title="Launch integration",TargetType="Program or file",Target=Process.GetCurrentProcess().MainModule.FileName,Arguments="--marker \""+Path.Combine(Store.Root,"launch marker.txt")+"\"" }; lib.Entries.Add(e); Store.Save(lib);
   var testWindow=new MainWindow(lib) { ShowInTaskbar=false, Opacity=0 };testWindow.SetCloseAfterLaunch(true); testWindow.Loaded+=(s,a)=>testWindow.Dispatcher.BeginInvoke(new Action(()=>testWindow.Launch(e))); app.Run(testWindow); return Store.Load().Entries[0].LastOpened.HasValue?0:1;
  }
  if(args.Length>1 && (args[0]=="--preview-editor" || args[0]=="--preview-game")) { var editor=new Editor(new Entry { Title="A new story", Media=args[0]=="--preview-game"?"Game":"Anime" }); Capture(editor,args[1]); return 0; }
  if(args.Length>1 && (args[0]=="--preview" || args[0]=="--preview-list" || args[0]=="--preview-filters")) {
   var samples=new Library(); string[] names={"Frieren","Hollow Knight","Dune","Monster","Spirited Away"}; string[] kinds={"Anime","Game","Book","Manga","Movie"};
   for(int i=0;i<names.Length;i++) samples.Entries.Add(new Entry { Title=names[i], Media=kinds[i], Status=Logic.States[i], Progress=i==0?12:0, Total=i==0?28:0, Score=i==0?(double?)9.5:null, LastOpened=i==0?(DateTime?)DateTime.UtcNow:null,Start=i<2?(DateTime?)new DateTime(2026,10,1):null,End=i==1?(DateTime?)new DateTime(2026,10,12):null });
   if(args.Length>2){string anime=Path.Combine(args[2],"anime-cover.jpg"),game=Path.Combine(args[2],"steam-cover.jpg");if(File.Exists(anime))samples.Entries[0].Cover=anime;if(File.Exists(game))samples.Entries[1].Cover=game;}
   if(args[0]=="--preview-list") samples.ViewMode="List";
   var w=new MainWindow(samples,true);if(args[0]=="--preview-filters"){w.Show();w.UpdateLayout();w.CaptureFilters(args[1]);w.Close();}else Capture(w,args[1]);return 0;
  }
  bool created; using(var mutex=new System.Threading.Mutex(true,"Local\\Backlauncher_"+Environment.UserName,out created)) {
   if(!created) { MessageBox.Show("Backlauncher is already running. Find its window in the taskbar.","Backlauncher"); return 0; }
   try{PortableData.Initialize();}catch(Exception ex){MessageBox.Show("Could not initialize portable data. Place Backlauncher in a writable folder.\n\n"+ex.Message,"Backlauncher",MessageBoxButton.OK,MessageBoxImage.Error);return 1;}
   Library data;
   try { data=Store.Load(); }
   catch(Exception ex) { MessageBox.Show("Could not read the library. No data will be overwritten.\n\n"+Store.FileName+"\n\nIf biblioteca.xml.bak exists, you can restore that backup.\n\n"+ex.Message,"Backlauncher",MessageBoxButton.OK,MessageBoxImage.Error); return 1; }
   var preferences=OptionsStore.Load();ThemeColors.Apply(preferences.Colors);ThemeFonts.Apply(preferences.TitleFontFamily,preferences.InterfaceFontFamily);app.Run(new MainWindow(data));
  }
  return 0;
 }
 static ScrollViewer FindEditorScroll(DependencyObject root){var scroll=root as ScrollViewer;if(scroll!=null)return scroll;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){scroll=FindEditorScroll(VisualTreeHelper.GetChild(root,i));if(scroll!=null)return scroll;}return null;}
 static void Capture(Window w,string path) {w.Show();w.UpdateLayout();var bmp=new RenderTargetBitmap((int)w.ActualWidth,(int)w.ActualHeight,96,96,PixelFormats.Pbgra32);bmp.Render(w);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))png.Save(f);w.Close();}
 internal static void CaptureVisual(FrameworkElement visual,string path){var bmp=new RenderTargetBitmap(Math.Max(1,(int)Math.Ceiling(visual.ActualWidth)),Math.Max(1,(int)Math.Ceiling(visual.ActualHeight)),96,96,PixelFormats.Pbgra32);bmp.Render(visual);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var file=File.Create(path))png.Save(file);}
}
public static class Test {
 static int n; static void Check(bool ok,string name) { if(!ok) throw new Exception("FAIL: "+name); n++; }
 static IEnumerable<string> VisualText(DependencyObject root){var text=root as TextBlock;if(text!=null)yield return text.Text;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(string value in VisualText(VisualTreeHelper.GetChild(root,i)))yield return value;}
 static bool BlackCaption(Window w){var bmp=new RenderTargetBitmap((int)w.ActualWidth,34,96,96,PixelFormats.Pbgra32);bmp.Render(w);var pixel=new byte[4];bmp.CopyPixels(new Int32Rect(300,10,1,1),pixel,4,0);return pixel[0]==0&&pixel[1]==0&&pixel[2]==0&&pixel[3]==255&&WindowChrome.GetWindowChrome(w).CaptionHeight==34;}
 public static int RunUI(string root) {
  Directory.CreateDirectory(root); Store.Root=root; Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;
  try {
   var lib=new Library(); lib.Entries.Add(new Entry { Title="Un anime", Media="Anime", Progress=4, Total=12,Start=new DateTime(2026,1,2),End=new DateTime(2026,2,3) }); lib.Entries.Add(new Entry { Title="Un juego", Media="Game", Progress=10, Total=1 });
   var w=new MainWindow(lib,true); w.Show(); w.UpdateLayout(); Check(!w.IsListVisible,"default cover view"); w.SetView("List"); w.UpdateLayout(); Check(w.IsListVisible && w.ListCount==2,"list toggle");
   Check(VisualText(w).Contains("02/01/2026")&&VisualText(w).Contains("03/02/2026"),"start and end dates rendered in table");
   Check(!VisualText(w).Contains("Historias por descubrir.")&&!VisualText(w).Any(t=>t.Contains("historias en tu biblioteca")||t.Contains("C A T Á L O G O")),"introductory text removed");
   Check(BlackCaption(w),"black caption rendered with drag region");
   w.SetFilters("","Game","All statuses"); Check(w.ListCount==1,"list media filter"); w.SetView("Covers"); Check(!w.IsListVisible,"back to covers"); w.SetView("List"); Check(w.ListCount==1,"filters preserved when toggling");
   Store.Save(lib); Check(Store.Load().ViewMode=="List","view preference persistence");
   w.SetFilters("",new[]{"Anime","Game"},new[]{"Planned","On hold"}); Check(w.ListCount==2,"multiple media and states OR within groups");
   w.SetFilters("juego",new[]{"Anime","Game"},new[]{"Planned"}); Check(w.ListCount==1,"search with multiple selections");
   w.SetFilters("",new[]{"Anime","Game"},new[]{"Completed"}); Check(w.ListCount==0,"AND between filter groups");
   w.SetFilters("",new string[0],Logic.States); Check(w.ListCount==0,"no media selected yields empty result");
   w.SetFilters("",Logic.Media,new string[0]); Check(w.ListCount==0,"no state selected yields empty result");
   w.SetFilters("",Logic.Media,Logic.States); Check(w.ListCount==2,"all checkbox options restore library"); w.Close();
   var editor=new Editor(lib.Entries[1]); editor.Show(); editor.UpdateLayout();Check(BlackCaption(editor),"black editor caption rendered"); Check(!editor.ProgressVisible,"game progress initially hidden"); editor.SetMedia("Anime"); Check(editor.ProgressVisible,"anime progress restored"); editor.SetMedia("Other"); Check(!editor.ProgressVisible,"other progress hidden"); editor.SetMedia("Book"); Check(editor.ProgressVisible,"book progress visible"); editor.Close();
   Check(Logic.Validate(lib.Entries[1])==null,"legacy game progress ignored"); Check(new EntryRow(lib.Entries[1],()=>{},()=>{}).Progress=="—","no game progress in table");
   File.WriteAllText(Path.Combine(root,"ui-test-results.txt"),"PASS: "+n+" UI checks\r\nView toggle, filters, preference persistence, media-specific progress."); return 0;
  } catch(Exception ex) { File.WriteAllText(Path.Combine(root,"ui-test-results.txt"),ex.ToString()); return 1; }
 }
 public static int Run(string root) {
  Directory.CreateDirectory(root); Store.Root=root; var log=new List<string>();
  try {
   var e=new Entry { Title="Prueba ñ",Target="https://example.com",Progress=2,Total=12,Score=8.5,Start=new DateTime(2026,1,1),Notes="Línea 1\nLínea 2" };
   Check(Logic.Validate(e)==null,"valid entry"); Check(Logic.LaunchInfo(e).FileName==e.Target,"web launch");
   e.Target="javascript:alert(1)"; Check(Logic.Validate(e)!=null,"reject non-web scheme"); e.Target="https://example.com";
   e.End=new DateTime(2025,1,1); Check(Logic.Validate(e)!=null,"date range"); e.End=null;
   e.Progress=13; Check(Logic.Validate(e)!=null,"progress range"); e.Progress=2;
   e.Score=11; Check(Logic.Validate(e)!=null,"rating range"); e.Score=8.5;
   var lib=new Library(); lib.Entries.Add(e); Store.Save(lib); var read=Store.Load(); Check(read.Entries[0].Notes==e.Notes && read.Entries[0].Title==e.Title && read.Entries[0].Score==8.5,"roundtrip");
   e.LastOpened=DateTime.UtcNow; Store.Save(lib); Check(File.Exists(Store.FileName+".bak"),"backup"); Check(Store.Read(Store.FileName+".bak").Entries[0].LastOpened==null,"backup previous version"); Check(Store.Load().Entries[0].LastOpened.HasValue,"last opened persisted");
   lib.Entries.Add(new Entry { Title="Other", Media="Book", Status="Completed" });
   Check(Logic.Query(lib.Entries,"","All media","All statuses","Last opened").First().Id==e.Id,"recent order");
   Check(Logic.Query(lib.Entries,"other","Book","Completed","Title").Count()==1,"combined filters"); Check(Logic.Query(lib.Entries,"other","Anime","Completed","Title").Count()==0,"filter excludes");
   e.TargetType="Program or file"; e.Target=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName; e.Arguments="--example \"a b\""; var pi=Logic.LaunchInfo(e); Check(pi.Arguments==e.Arguments && pi.WorkingDirectory==Path.GetDirectoryName(e.Target),"executable arguments");
   e.Target=Path.Combine(root,"missing.exe"); bool rejected=false; try { Logic.LaunchInfo(e); } catch { rejected=true; } Check(rejected,"missing executable");
   Check(Logic.Unit("Book")=="Volumes" && Logic.Unit("Anime")=="Chapters","media units");
   File.WriteAllText(Path.Combine(root,"test-results.txt"),"PASS: "+n+" checks\r\nPersistence, backup, validation, filters, sort, launch configuration."); return 0;
  } catch(Exception ex) { File.WriteAllText(Path.Combine(root,"test-results.txt"),ex.ToString()); return 1; }
 }
}
}
