using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Data;
using System.Runtime.InteropServices;

namespace BacklauncherApp {
public static class InteractionStyles {
 public static void Install(Application app){
  // Replace the Windows dotted focus adorner, retaining a visible keyboard cue.
  app.Resources[SystemParameters.FocusVisualStyleKey]=(Style)ThemeColors.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Control'><Setter Property='Template'><Setter.Value><ControlTemplate><Border BorderBrush='#9DA8BF' BorderThickness='1' CornerRadius='3' Opacity='.6'/></ControlTemplate></Setter.Value></Setter></Style>");
  app.Resources[typeof(Slider)]=(Style)ThemeColors.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>
   <Setter Property='MinHeight' Value='24'/><Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='Foreground' Value='#BBDDEB'/>
   <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'><Grid Background='Transparent' Margin='2,0'>
    <Border Height='4' Background='#303849' CornerRadius='2' VerticalAlignment='Center'/>
    <Track x:Name='PART_Track' Minimum='{TemplateBinding Minimum}' Maximum='{TemplateBinding Maximum}' Value='{TemplateBinding Value}' IsDirectionReversed='{TemplateBinding IsDirectionReversed}'>
     <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Height='4' Background='#BBDDEB' CornerRadius='2'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb Width='16' Height='16'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse x:Name='dot' Fill='#BBDDEB' Stroke='#11141D' StrokeThickness='2'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='dot' Property='Fill' Value='#EDF0F8'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
    </Track></Grid><ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
  app.Resources["EntryLink"]=(Style)ThemeColors.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Setter Property='Cursor' Value='Hand'/><Setter Property='HorizontalContentAlignment' Value='Stretch'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border Background='Transparent'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Stretch'/></Border></ControlTemplate></Setter.Value></Setter></Style>");
 }
 public static TextBlock FilterLabel(string text){var label=UI.Label(text,10,UI.Muted);label.Margin=new Thickness(5,-2,0,2);return label;}
 // A narrow editor stacks date fields instead of allowing intrinsic control widths to clip.
 public static void AdaptColumns(Grid grid,double breakpoint){
  var children=grid.Children.OfType<FrameworkElement>().OrderBy(Grid.GetColumn).ToArray();
  var widths=grid.ColumnDefinitions.Select(c=>c.Width).ToArray();bool? last=null;
  grid.SizeChanged+=(s,e)=>{bool narrow=e.NewSize.Width<breakpoint;if(last==narrow)return;last=narrow;grid.RowDefinitions.Clear();
   for(int i=0;i<children.Length;i++){Grid.SetColumn(children[i],narrow?0:i);Grid.SetRow(children[i],narrow?i:0);if(narrow)grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});}
   for(int i=0;i<widths.Length;i++)grid.ColumnDefinitions[i].Width=narrow?(i==0?new GridLength(1,GridUnitType.Star):new GridLength(0)):(children[i].Visibility==Visibility.Collapsed?new GridLength(0):widths[i].Value==0?new GridLength(1,GridUnitType.Star):widths[i]);
  };
 }
}
public partial class MainWindow {
 public static int InteractionTest(string root){
  System.IO.Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;int checks=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);checks++;};
  try{
   var library=new Library();library.Entries.Add(new Entry{Title="Responsive entry",Media="Game",Status="Completed",Notes="Test notes",Start=new DateTime(2020,1,2),End=new DateTime(2020,2,3),Score=8.5});Store.Save(library);
   var main=new MainWindow(library);main.Show();main.SetView("List");main.UpdateLayout();check(main.InlineEditor,"shared side editor default");
   check(main.table.BorderThickness==new Thickness(0),"no exterior List border");check(!TrialVisuals<Button>(main.table).Any(b=>Convert.ToString(b.Content)=="Edit"),"List has no Edit button");
   var row=main.RowFor(library.Entries[0].Id);row.Edit.Execute(null);main.UpdateLayout();check(main.inlineEditor!=null&&main.editorPanel.IsVisible,"title command opens embedded editor");check(!Application.Current.Windows.OfType<Editor>().Any(w=>w.IsVisible),"embedded editor does not show a second window");
   foreach(double width in new[]{1280.0,1000,800}){main.Width=width;main.Height=720;main.UpdateLayout();ReviewTests.Pump(60);var scroll=TrialVisuals<ScrollViewer>(main.editorPanel).First();check(scroll.ScrollableWidth==0,"embedded editor has no horizontal overflow at "+width);check(main.editorPanel.ActualWidth>=300,"panel keeps usable width");check(main.editorPanel.BorderThickness==new Thickness(1),"embedded panel has all four borders");var dateControls=TrialVisuals<DatePicker>(main.editorPanel).ToArray();var scoreLabel=TrialVisuals<TextBlock>(main.editorPanel).Single(t=>t.Text=="Score");var startLabel=TrialVisuals<TextBlock>(main.editorPanel).Single(t=>t.Text=="Start date");var endLabel=TrialVisuals<TextBlock>(main.editorPanel).Single(t=>t.Text=="End date");check(Math.Abs(startLabel.TranslatePoint(new Point(),main.editorPanel).Y-endLabel.TranslatePoint(new Point(),main.editorPanel).Y)<1,"inline dates share a row at "+width);if(width==1280)check(Math.Abs(startLabel.TranslatePoint(new Point(),main.editorPanel).Y-scoreLabel.TranslatePoint(new Point(),main.editorPanel).Y)<1,"wide inline editor keeps score beside dates");check(dateControls[0].SelectedDate==new DateTime(2020,1,2)&&dateControls[1].SelectedDate==new DateTime(2020,2,3),"date values survive responsive layout");Program.CaptureVisual(main,System.IO.Path.Combine(root,"inline-"+width+".png"));}
   var title=TrialVisuals<TextBox>(main.editorPanel).First();title.Text="Saved inline";main.inlineEditor.Save();check(main.inlineEditor==null&&Store.Load().Entries[0].Title=="Saved inline","inline save persists and releases editor");
   main.LaunchFromListCover=true;row=main.RowFor(library.Entries[0].Id);check(row.CoverOpen==row.Open&&row.OpenVisibility==Visibility.Collapsed,"cover launch setting exposes command and hides Open");main.LaunchFromListCover=false;row=main.RowFor(library.Entries[0].Id);check(row.CoverOpen==null&&row.OpenVisibility==Visibility.Visible,"cover launch can be disabled");
   main.ColoredGroupNames=true;main.GroupLabelStyle=true;main.SetGroup("Media");main.UpdateLayout();main.ListGroupOpacity=.35;var heading=TrialVisuals<TextBlock>(main.table).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(((Border)heading.Parent).Background.Opacity==1,"header opacity leaves group badges unchanged");var columnHeader=TrialVisuals<GridViewColumnHeader>(main.table).First(h=>Convert.ToString(h.Content)=="TITLE");check(Math.Abs(columnHeader.Background.Opacity-.35)<.001&&columnHeader.Opacity==1,"column header background opacity leaves text opaque");main.ListGroupOpacity=0;check(columnHeader.Background.Opacity==0,"column header background can be fully transparent");main.ListGroupOpacity=1;check(columnHeader.Background.Opacity==1,"column header background can be fully opaque");main.ListGroupOpacity=.35;
   main.Width=1280;main.UpdateLayout();main.Edit(library.Entries[0]);main.UpdateLayout();Program.CaptureVisual(main,System.IO.Path.Combine(root,"inline-list.png"));main.CloseInline(false);
   int windows=Application.Current.Windows.Count;for(int i=0;i<20;i++){main.Edit(library.Entries[0]);main.UpdateLayout();main.CloseInline(false);}check(Application.Current.Windows.Count==windows,"repeated panel close unregisters hidden Window instances");
   main.InlineEditor=true;main.SetView("Covers");main.Edit(library.Entries[0]);main.UpdateLayout();check(main.inlineEditor!=null,"Covers supports the optional embedded editor");main.CloseInline(false);main.InlineEditor=true;main.SetView("List");
   var swatch=new Window{Width=200,Height=200,WindowStyle=WindowStyle.None,Background=new SolidColorBrush(Color.FromRgb(35,69,103)),ShowInTaskbar=false};swatch.Show();swatch.UpdateLayout();ReviewTests.Pump(100);var pixel=swatch.PointToScreen(new Point(70,100));var dropper=new ScreenColorPicker{Owner=swatch};dropper.Show();dropper.Opacity=0;ReviewTests.Pump(100);string sampled=ScreenColorPicker.ReadPixel((int)pixel.X,(int)pixel.Y);if(sampled==null)System.IO.File.WriteAllText(System.IO.Path.Combine(root,"screen-sampling-limit.txt"),"Screen DC sampling unavailable in this test desktop. Native screen color accuracy is not verified here.");else check(sampled=="#234567","eyedropper samples the underlying screen through its transparent overlay");dropper.Close();swatch.Close();
   var options=new AboutWindow{Owner=main};options.Show();options.UpdateLayout();var tabs=TrialVisuals<TabControl>(options).Single();OptionTestTools.Select(options,"Colors");options.UpdateLayout();Program.CaptureVisual(options,System.IO.Path.Combine(root,"eyedroppers.png"));check(OptionTestTools.Find<Button>(options).Count(b=>System.Windows.Automation.AutomationProperties.GetName(b).StartsWith("Pick "))==ThemeColors.All.Count(),"every color has an eyedropper");OptionTestTools.Select(options,"List view");options.UpdateLayout();var headerSlider=TrialVisuals<Slider>(options).Single(sl=>System.Windows.Automation.AutomationProperties.GetName(sl)=="Group background opacity");headerSlider.Value=0;check(columnHeader.Background.Opacity==0,"Options slider updates real column headers immediately");headerSlider.Value=.35;Program.CaptureVisual(options,System.IO.Path.Combine(root,"sliders.png"));options.Close();
   OptionsStore.Save(main.CurrentSettings());main.Close();var reopened=new MainWindow(library);check(reopened.ListGroupOpacity==.35&&reopened.InlineEditor,"new preferences round trip");reopened.Close();
   foreach(bool isNew in new[]{false,true}){var editor=new Editor(library.Entries[0],true,isNew);editor.Show();editor.Width=400;editor.Height=620;editor.UpdateLayout();ReviewTests.Pump(60);var scroll=TrialVisuals<ScrollViewer>(editor).First();check(scroll.ScrollableWidth==0,"narrow modal editor has no horizontal overflow");Program.CaptureVisual(editor,System.IO.Path.Combine(root,isNew?"new-narrow.png":"edit-narrow.png"));scroll.ScrollToEnd();editor.UpdateLayout();Program.CaptureVisual(editor,System.IO.Path.Combine(root,isNew?"new-narrow-bottom.png":"edit-narrow-bottom.png"));var launchType=TrialVisuals<ComboBox>(editor).Single(c=>c.Items.Contains("Playlist"));foreach(string kind in new[]{"Playlist","Steam","RetroArch","Program or file"}){launchType.SelectedItem=kind;editor.UpdateLayout();check(scroll.ScrollableWidth==0,"narrow "+kind+" fields stay within the viewport");}editor.Close();}
   System.IO.File.WriteAllText(System.IO.Path.Combine(root,"interaction-results.txt"),"PASS: "+checks+" interaction and responsiveness checks");return 0;
  }catch(Exception ex){System.IO.File.WriteAllText(System.IO.Path.Combine(root,"interaction-results.txt"),ex.ToString());return 1;}
 }
 bool inlineEditorEnabled=true,launchFromListCover;double listGroupOpacity=1;
 bool hideSearchBox;FrameworkElement searchContainer;
 internal bool HideSearchBox{get{return hideSearchBox;}set{hideSearchBox=value;if(searchContainer!=null)searchContainer.Visibility=value?Visibility.Collapsed:Visibility.Visible;if(value&&search!=null)search.Clear();ScheduleSettings();}}
 Grid workspace;Border editorPanel;Editor inlineEditor;
 internal bool InlineEditor{get{return inlineEditorEnabled;}set{inlineEditorEnabled=value;ScheduleSettings();}}
 internal bool LaunchFromListCover{get{return launchFromListCover;}set{launchFromListCover=value;Refresh();}}
 SolidColorBrush listHeaderBackground;
 internal double ListGroupOpacity{get{return listGroupOpacity;}set{listGroupOpacity=CoverFraming.Clamp(value,0,1,1);if(table!=null)UpdateListHeaderBackground(table);ScheduleSettings();}}
 void UpdateListHeaderBackground(ListView list){if(listHeaderBackground==null){listHeaderBackground=new SolidColorBrush();BindingOperations.SetBinding(listHeaderBackground,SolidColorBrush.ColorProperty,new Binding("Color"){Source=UI.Brush("#252C3C")});}listHeaderBackground.Opacity=listGroupOpacity;list.Resources["ListHeaderBackground"]=listHeaderBackground;}
 void InitializeEditorPanel(DockPanel root){workspace=new Grid();workspace.ColumnDefinitions.Add(new ColumnDefinition());workspace.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(0)});workspace.Children.Add(results);editorPanel=new Border{BorderBrush=UI.Line,BorderThickness=new Thickness(1),Background=UI.Brush("EditorBackground"),Margin=new Thickness(12,0,0,0),Visibility=Visibility.Collapsed};Grid.SetColumn(editorPanel,1);workspace.Children.Add(editorPanel);root.Children.Add(workspace);workspace.SizeChanged+=(s,e)=>SizeEditorPanel();Closing+=(s,e)=>{if(inlineEditor!=null&&!DismissInline())e.Cancel=true;};}
 void SizeEditorPanel(){workspace.ColumnDefinitions[1].Width=new GridLength(inlineEditor==null?0:Math.Min(470,Math.Max(320,workspace.ActualWidth*.46)));}
 bool DismissInline(){if(inlineEditor==null)return true;if(!inlineEditor.ConfirmDiscard())return false;CloseInline(false);return true;}
 void CloseInline(bool saved){var editor=inlineEditor;inlineEditor=null;editorPanel.Child=null;editorPanel.Visibility=Visibility.Collapsed;SizeEditorPanel();if(editor!=null){editor.CleanupDownloads(saved);editor.ReleaseInline();}}
 void ShowInline(Editor editor,Entry entry){inlineEditor=editor;editorPanel.Child=editor.Embed(this,accepted=>{if(accepted&&!CommitEditor(editor,entry))return;CloseInline(accepted);});editorPanel.Visibility=Visibility.Visible;SizeEditorPanel();}
}
public partial class Editor {
 Window embeddedOwner;Action<bool> completed;FrameworkElement form;bool dirty;
 FrameworkElement[] dateFields;int dateLayout=-1;bool dateLayoutHasStart;
 Window DialogHost{get{return embeddedOwner??this;}}
 void Complete(bool accepted){if(completed!=null)completed(accepted);else DialogResult=accepted;}
 internal FrameworkElement Embed(Window owner,Action<bool> callback){embeddedOwner=owner;completed=callback;Content=null;form.Margin=new Thickness(18,14,12,14);form.Loaded+=(s,e)=>title.Focus();return form;}
 internal void ReleaseInline(){completed=null;embeddedOwner=null;coverPreview.Source=null;Close();}
 internal bool ConfirmDiscard(){return !dirty||MessageBox.Show(DialogHost,"Discard unsaved changes to this entry?","Edit entry",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;}
 void InitializeResponsiveEditor(DockPanel root){form=root;
  root.AddHandler(TextBox.TextChangedEvent,new TextChangedEventHandler((s,e)=>{if(root.IsLoaded)dirty=true;}));root.AddHandler(System.Windows.Controls.Primitives.Selector.SelectionChangedEvent,new SelectionChangedEventHandler((s,e)=>{if(root.IsLoaded&&!updatingCoreChoices)dirty=true;}));
  root.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){Complete(false);e.Handled=true;}else if(e.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.Control){Save();e.Handled=true;}};
  dateFields=dates.Children.OfType<FrameworkElement>().OrderBy(Grid.GetColumn).ToArray();dates.SizeChanged+=(s,e)=>LayoutDateFields();
 }
 void LayoutDateFields(){
  if(dateFields==null)return;bool hasStart=startFields.Visibility==Visibility.Visible;
  double width=dates.ActualWidth;int layout=width>=(embeddedOwner==null?460:340)||!hasStart&&width>=220?3:embeddedOwner!=null&&width>=240?2:1;
  if(dateLayout==layout&&dateLayoutHasStart==hasStart)return;dateLayout=layout;dateLayoutHasStart=hasStart;
  dates.RowDefinitions.Clear();for(int i=0;i<(layout==3?1:layout==2?2:3);i++)dates.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  for(int i=0;i<3;i++){var field=dateFields[i];Grid.SetColumn(field,layout==3?i:layout==2&&i==1?1:0);Grid.SetRow(field,layout==3?0:layout==2?(i==2?1:0):i);Grid.SetColumnSpan(field,layout==2&&i==2?2:1);field.Width=layout==2&&i==2?110:double.NaN;field.HorizontalAlignment=layout==2&&i==2?HorizontalAlignment.Left:HorizontalAlignment.Stretch;field.Margin=new Thickness(0,0,i<2&&layout>1?(embeddedOwner==null?12:8):0,0);}
  dates.ColumnDefinitions[0].Width=layout==3&&!hasStart?new GridLength(0):new GridLength(1,GridUnitType.Star);
  dates.ColumnDefinitions[1].Width=layout>1?new GridLength(1,GridUnitType.Star):new GridLength(0);
  dates.ColumnDefinitions[2].Width=layout==3?new GridLength(.65,GridUnitType.Star):new GridLength(0);
 }
}
// Sampling uses a desktop DC only for the duration of a click; no polling timer or retained screenshot.
public sealed class ScreenColorPicker:Window {
 System.Windows.Threading.DispatcherTimer sampleTimer;
 [StructLayout(LayoutKind.Sequential)] struct PixelPoint{public int X,Y;}
 [DllImport("user32.dll")]static extern bool GetCursorPos(out PixelPoint point);
 [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr window);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr window,IntPtr dc);
 [DllImport("gdi32.dll")]static extern uint GetPixel(IntPtr dc,int x,int y);
 internal static string ReadPixel(int x,int y){IntPtr dc=GetDC(IntPtr.Zero);if(dc==IntPtr.Zero)return null;try{uint pixel=GetPixel(dc,x,y);return pixel==0xffffffff?null:string.Format("#{0:X2}{1:X2}{2:X2}",pixel&255,(pixel>>8)&255,(pixel>>16)&255);}finally{ReleaseDC(IntPtr.Zero,dc);}}
 public string SelectedHex{get;private set;} public bool SamplingFailed{get;private set;}
 public ScreenColorPicker(){WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=new SolidColorBrush(Color.FromArgb(1,0,0,0));Opacity=1;ShowInTaskbar=false;Topmost=true;Cursor=Cursors.Cross;Left=SystemParameters.VirtualScreenLeft;Top=SystemParameters.VirtualScreenTop;Width=SystemParameters.VirtualScreenWidth;Height=SystemParameters.VirtualScreenHeight;
  Content=new Border{Background=UI.Paper,CornerRadius=new CornerRadius(8),Padding=new Thickness(18),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,30,0,0),Child=UI.Label("Click a color anywhere on screen · Esc to cancel",16,UI.Text),IsHitTestVisible=false};
  PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){DialogResult=false;e.Handled=true;}};
  MouseRightButtonDown+=(s,e)=>DialogResult=false;
  // A nonzero alpha captures the click. Remove the overlay from composition before
  // sampling so neither its tint nor the instruction banner can change the result.
  MouseLeftButtonDown+=(s,e)=>{if(sampleTimer!=null)return;PixelPoint point;if(!GetCursorPos(out point))return;Opacity=0;sampleTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};sampleTimer.Tick+=(sender,args)=>{sampleTimer.Stop();SelectedHex=ReadPixel(point.X,point.Y);SamplingFailed=SelectedHex==null;DialogResult=!SamplingFailed;};sampleTimer.Start();};
  Closed+=(s,e)=>{if(sampleTimer!=null){sampleTimer.Stop();sampleTimer=null;}};
 }
}
}
