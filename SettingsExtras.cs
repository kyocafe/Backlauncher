using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace BacklauncherApp {
[Flags]
public enum ListLabelFields {
 None=0, Title=1, Media=2, Status=4, Progress=8, Score=16, Start=32, End=64, LastOpened=128, Notes=256,
 All=Title|Media|Status|Progress|Score|Start|End|LastOpened|Notes
}
[Flags]
public enum CoverDetailFields {
 None=0, Title=1, Status=2, Progress=4, Score=8, Notes=16,
 All=Title|Status|Progress|Score|Notes
}
public enum CoverLabelPosition { BelowTitle, TopLeft, TopRight, BottomLeft, BottomRight }
public class ListLabelBackgroundConverter:IMultiValueConverter {
 public object Convert(object[] values,Type targetType,object parameter,CultureInfo culture){
  var brush=values[0] as SolidColorBrush;
  if(brush==null||!(values[1] is Color)||!(values[2] is double))return DependencyProperty.UnsetValue;
  double opacity=(double)values[2];
  if(opacity==1)return brush;
  var background=new SolidColorBrush((Color)values[1]){Opacity=opacity};
  background.Freeze();
  return background;
 }
 public object[] ConvertBack(object value,Type[] targetTypes,object parameter,CultureInfo culture){throw new NotSupportedException();}
}
public class ListLabelContrastConverter:IMultiValueConverter {
 static double LinearChannel(byte channel){
  double srgb=channel/255.0;
  return srgb<=.04045?srgb/12.92:Math.Pow((srgb+.055)/1.055,2.4);
 }
 static byte Blend(byte foreground,byte background,double opacity){
  return (byte)Math.Round(foreground*opacity+background*(1-opacity));
 }
 public object Convert(object[] values,Type targetType,object parameter,CultureInfo culture){
  if(!(values[0] is Color)||!(values[1] is double)||!(values[2] is Color))return DependencyProperty.UnsetValue;
  var color=(Color)values[0];
  var surface=(Color)values[2];
  double opacity=(double)values[1]*color.A/255;
  color=Color.FromRgb(Blend(color.R,surface.R,opacity),Blend(color.G,surface.G,opacity),Blend(color.B,surface.B,opacity));
  double luminance=.2126*LinearChannel(color.R)+.7152*LinearChannel(color.G)+.0722*LinearChannel(color.B);
  return luminance>=.179129?Brushes.Black:Brushes.White;
 }
 public object[] ConvertBack(object value,Type[] targetTypes,object parameter,CultureInfo culture){throw new NotSupportedException();}
}
public class GroupHeadingBrushConverter:IValueConverter {
 readonly Func<string,Brush> color;
 public GroupHeadingBrushConverter(Func<string,Brush> getColor){color=getColor;}
 public object Convert(object value,Type targetType,object parameter,CultureInfo culture){return color(System.Convert.ToString(value));}
 public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture){return Binding.DoNothing;}
}
public partial class MainWindow {
 public static int SettingsExtrasTest(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;int count=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
  try{
   var library=new Library();string title="A very long story title that should wrap into two lines with room for details below";library.Entries.Add(new Entry{Title=title,Media="Anime",Status="Completed",Progress=12,Total=12,Notes="A note",Score=8.5});
   var main=new MainWindow(library);main.Show();main.UpdateLayout();check(!main.ColoredGroupNames&&!main.TwoLineCoverTitles&&main.ListCoverScale==1,"old preferences retain original defaults");
   var options=new AboutWindow{Owner=main};options.Show();options.UpdateLayout();var checks=OptionTestTools.Find<CheckBox>(options).ToList();var colored=checks.Single(c=>Convert.ToString(c.Content)=="Use media/status colors for group names");var twoLines=checks.Single(c=>Convert.ToString(c.Content)=="Two-line titles");var sharing=checks.Single(c=>Convert.ToString(c.Content)=="Share rows between groups");check(Convert.ToString(((FrameworkElement)sharing.Parent).Tag)=="SettingsSection:Covers/Layout"&&Convert.ToString(((FrameworkElement)colored.Parent).Tag)=="SettingsSection:General","view-specific and shared options are separated");
   main.SetGroup("Media");main.UpdateLayout();var heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(ReferenceEquals(heading.Foreground,UI.Brush("GroupTitle")),"unchecked groups retain accent");
   colored.IsChecked=true;main.UpdateLayout();heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(ReferenceEquals(heading.Foreground,UI.Brush("MediaGroupAnime")),"cover media heading uses its media color");
   main.SetGroup("Status");main.UpdateLayout();heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(ReferenceEquals(heading.Foreground,UI.StatusColor("Completed")),"cover status heading uses status color");
   main.SetView("List");main.UpdateLayout();heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(ReferenceEquals(heading.Foreground,UI.StatusColor("Completed")),"list status heading uses status color");
   main.SetGroup("Media");main.UpdateLayout();heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(ReferenceEquals(heading.Foreground,UI.Brush("MediaGroupAnime")),"list media heading uses media color");
   ThemeColors.Apply(new[]{new ColorSetting{Key="#914B53",Hex="#123456"}});main.UpdateLayout();check(((SolidColorBrush)heading.Foreground).Color==(Color)ColorConverter.ConvertFromString("#123456"),"group heading follows a changed palette");ThemeColors.Apply(null);
   main.SetView("Covers");main.SetGroup("None");main.UpdateLayout();double oneLineHeight=((FrameworkElement)main.cards.Children[0]).ActualHeight;
   twoLines.IsChecked=true;main.UpdateLayout();var cardTitle=TrialVisuals<TextBlock>(main.cards).Single(t=>t.Text==title&&t.FontSize==17);check(cardTitle.TextWrapping==TextWrapping.Wrap&&Math.Abs(cardTitle.ActualHeight-44)<1,"title reserves exactly two lines");check(((FrameworkElement)main.cards.Children[0]).ActualHeight>oneLineHeight+25,"two-line cards gain breathing room");
   library.Entries[0].Title="Short title";main.Refresh();main.UpdateLayout();var titleArea=TrialVisuals<Grid>(main.cards).Single(g=>Convert.ToString(g.Tag)=="CoverTitleArea");var shortTitle=titleArea.Children.OfType<TextBlock>().Single();var note=titleArea.Children.OfType<Border>().Single();check(Math.Abs(shortTitle.TranslatePoint(new Point(),titleArea).Y-(titleArea.ActualHeight-shortTitle.ActualHeight)/2)<1,"single-line title is vertically centered in the two-line area");check(Math.Abs(note.TranslatePoint(new Point(),titleArea).Y)<1&&note.HorizontalAlignment==HorizontalAlignment.Right,"notes icon is at the top right");
   var label=checks.Single(c=>Convert.ToString(c.Content)=="Label style");check(label.Visibility==Visibility.Visible,"label style visible when group colors are enabled");label.IsChecked=true;main.SetGroup("Media");main.UpdateLayout();heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");var badge=(Border)heading.Parent;check(ReferenceEquals(badge.Background,UI.MediaColor("Anime"))&&ReferenceEquals(heading.Foreground,ThemeColors.LabelText("Anime",true)),"media badge matches label background and text");Program.CaptureVisual(main,Path.Combine(root,"short-title-label.png"));
   main.SetGroup("Status");main.UpdateLayout();heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(ReferenceEquals(((Border)heading.Parent).Background,ThemeColors.StatusBackground("Completed"))&&ReferenceEquals(heading.Foreground,ThemeColors.LabelText("Completed",false)),"status badge uses status background with dark text");
   colored.IsChecked=false;main.UpdateLayout();check(label.Visibility==Visibility.Collapsed,"label style hides when parent is disabled");heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(ReferenceEquals(((Border)heading.Parent).Background,Brushes.Transparent),"disabling parent removes badge styling");colored.IsChecked=true;
   library.Entries[0].Title=title;main.Refresh();main.SetGroup("Media");main.UpdateLayout();Program.CaptureVisual(main,Path.Combine(root,"two-line-covers.png"));
   main.SetView("List");main.SetGroup("None");main.UpdateLayout();var row=main.RowFor(library.Entries[0].Id);double textSize=row.Text16;var style=main.table.ItemContainerStyle;
   var slider=OptionTestTools.Find<Slider>(options).Single(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="List cover size");
   slider.Value=.5;main.UpdateLayout();var cover=TrialVisuals<Border>(main.table).Single(b=>Convert.ToString(b.Tag)=="ListCover");check(Math.Abs(cover.ActualWidth-32)<1&&Math.Abs(cover.ActualHeight-47)<1,"list cover slider reduces actual thumbnail dimensions");double smallRow=row.RowHeight;
   slider.Value=1.5;main.UpdateLayout();cover=TrialVisuals<Border>(main.table).Single(b=>Convert.ToString(b.Tag)=="ListCover");check(Math.Abs(cover.ActualWidth-96)<1&&Math.Abs(cover.ActualHeight-141)<1,"list cover slider increases actual thumbnail dimensions");check(row.Text16==textSize&&main.RowFor(library.Entries[0].Id)==row&&ReferenceEquals(style,main.table.ItemContainerStyle),"thumbnail resize preserves text size, rows and style");check(row.RowHeight>smallRow,"list row fits larger cover");
   main.SetEntrySize(.75);main.ListFontScale=1.5;main.UpdateLayout();var container=(ListViewItem)main.table.ItemContainerGenerator.ContainerFromIndex(0);cover=TrialVisuals<Border>(main.table).Single(b=>Convert.ToString(b.Tag)=="ListCover");var bounds=cover.TransformToAncestor(container).TransformBounds(new Rect(0,0,cover.ActualWidth,cover.ActualHeight));check(bounds.Top>=-1&&bounds.Bottom<=container.ActualHeight+1,"large cover remains inside row at small entry size and large font");
   main.SetGroup("Media");main.UpdateLayout();heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(ReferenceEquals(((Border)heading.Parent).Background,UI.MediaColor("Anime"))&&((Border)heading.Parent).Padding.Left==10,"list group uses badge styling");
   var hideLines=checks.Single(c=>Convert.ToString(c.Content)=="Hide separators");hideLines.IsChecked=true;main.UpdateLayout();container=(ListViewItem)main.table.ItemContainerGenerator.ContainerFromIndex(0);check(ReferenceEquals(container.BorderBrush,Brushes.Transparent),"list row separators hidden");check(ReferenceEquals(main.table.Resources["ListHeaderSeparator"],Brushes.Transparent),"list header and group divider resource hidden");hideLines.IsChecked=false;main.UpdateLayout();check(!ReferenceEquals(container.BorderBrush,Brushes.Transparent),"list separators can be restored");hideLines.IsChecked=true;main.UpdateLayout();ReviewTests.Pump(100);check(ReferenceEquals(((Border)container.Template.FindName("row",container)).BorderBrush,Brushes.Transparent),"rendered row border is transparent");check(ReferenceEquals(((Border)((Border)heading.Parent).Parent).BorderBrush,Brushes.Transparent),"rendered group divider is transparent");
   Program.CaptureVisual(main,Path.Combine(root,"list-covers.png"));options.UpdateLayout();Program.CaptureVisual(options,Path.Combine(root,"settings.png"));
   var coverNames=OptionTestTools.Find<Slider>(options).Single(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="Covers group name size");var listNames=OptionTestTools.Find<Slider>(options).Single(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="List group name size");
   coverNames.Value=1.4;main.UpdateLayout();check(main.ListGroupFontScale==1&&Math.Abs(heading.FontSize-18)<.01,"Covers group slider leaves List headings unchanged");
   main.SetView("Covers");main.UpdateLayout();heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(Math.Abs(heading.FontSize-25.2)<.01,"Covers group heading uses selected size");main.CoverFontScale=1.25;main.UpdateLayout();heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(Math.Abs(heading.FontSize-25.2)<.01,"entry font size does not change group name size");main.CoverFontScale=1;
   main.SetView("List");main.UpdateLayout();listNames.Value=.8;main.UpdateLayout();heading=TrialVisuals<TextBlock>(main).Single(t=>Convert.ToString(t.Tag)=="GroupHeading");check(Math.Abs(heading.FontSize-14.4)<.01&&main.CoverGroupFontScale==1.4,"List group slider updates its heading independently");
   var sections=OptionTestTools.Find<StackPanel>(options).Where(p=>Convert.ToString(p.Tag).StartsWith("SettingsSection:")).ToList();check(sections.Select(p=>Convert.ToString(p.Tag)).SequenceEqual(new[]{"SettingsSection:General","SettingsSection:Custom background","SettingsSection:Library","SettingsSection:Covers/Actions","SettingsSection:Covers/Layout","SettingsSection:Covers/Information","SettingsSection:Covers/Labels","SettingsSection:Covers/Text","SettingsSection:List/Actions","SettingsSection:List/Layout","SettingsSection:List/Labels","SettingsSection:List/Text"}),"Settings has Custom background above Library");
   foreach(string section in new[]{"General","Covers","List"}){var selectedTab=OptionTestTools.Select(options,section=="General"?"Settings":section=="Covers"?"Cover view":"List view");var scroll=(ScrollViewer)selectedTab.Content;var panel=sections.Single(p=>Convert.ToString(p.Tag)=="SettingsSection:"+(section=="General"?section:section+"/Actions"));scroll.ScrollToVerticalOffset(panel.TranslatePoint(new Point(),(UIElement)scroll.Content).Y);options.UpdateLayout();ReviewTests.Pump(50);Program.CaptureVisual(options,Path.Combine(root,"settings-"+section.ToLowerInvariant()+".png"));}
   check(!main.HideGroupSeparators&&!main.ColoredGroupSeparators&&main.CoverBorderWidth==1&&main.CoverHorizontalSpacing==16,"new options preserve previous defaults");
   var hideGroups=checks.Single(c=>Convert.ToString(c.Content)=="Hide group separators");var colorLines=checks.Single(c=>Convert.ToString(c.Content)=="Use media/status colors for group separators");hideLines.IsChecked=false;main.SetView("Covers");main.SetGroup("Media");main.UpdateLayout();var coverLine=TrialVisuals<Border>(main.groupedCards).Single(b=>Convert.ToString(b.Tag)=="CoverGroupSeparator");hideGroups.IsChecked=true;check(coverLine.Visibility==Visibility.Collapsed,"shared option hides cover group separators");hideGroups.IsChecked=false;colored.IsChecked=false;main.UpdateLayout();coverLine=TrialVisuals<Border>(main.groupedCards).Single(b=>Convert.ToString(b.Tag)=="CoverGroupSeparator");colorLines.IsChecked=true;check(ReferenceEquals(coverLine.Background,UI.MediaColor("Anime"))&&coverLine.Visibility==Visibility.Visible,"media separators are colored independently of group-name colors");ThemeColors.Apply(new[]{new ColorSetting{Key="#914B53",Hex="#234567"}});check(((SolidColorBrush)coverLine.Background).Color.ToString()=="#FF234567","group separator follows live media palette edits");ThemeColors.Apply(null);colored.IsChecked=true;
   main.SetView("List");main.UpdateLayout();var listLine=TrialVisuals<Border>(main.table).Single(b=>Convert.ToString(b.Tag)=="ListGroupSeparator");check(ReferenceEquals(listLine.BorderBrush,UI.MediaColor("Anime")),"list uses the same per-media separator color");hideGroups.IsChecked=true;check(ReferenceEquals(listLine.BorderBrush,Brushes.Transparent)&&!ReferenceEquals(main.table.Resources["ListRowSeparator"],Brushes.Transparent),"group lines hide independently of list row separators");hideGroups.IsChecked=false;main.SetGroup("Status");main.UpdateLayout();listLine=TrialVisuals<Border>(main.table).Single(b=>Convert.ToString(b.Tag)=="ListGroupSeparator");check(ReferenceEquals(listLine.BorderBrush,UI.StatusColor("Completed")),"status separators use the corresponding status color");colorLines.IsChecked=false;check(ReferenceEquals(listLine.BorderBrush,UI.GroupLine),"turning group colors off restores the shared separator color");colorLines.IsChecked=true;
   main.SetView("Covers");main.SetGroup("None");main.SetEntrySize(1);main.UpdateLayout();var originalCard=(Border)main.cards.Children[0];var coverSurface=(Grid)((StackPanel)originalCard.Child).Children[0];double contentWidth=coverSurface.ActualWidth,contentHeight=coverSurface.ActualHeight;var borderSlider=OptionTestTools.Find<Slider>(options).Single(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="Entry border width");var spacingSlider=OptionTestTools.Find<Slider>(options).Single(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="Horizontal entry spacing");borderSlider.Value=0;main.UpdateLayout();double borderlessHeight=originalCard.ActualHeight;check(originalCard.BorderThickness==new Thickness(0)&&Math.Abs(originalCard.ActualWidth-contentWidth)<.01,"minimum removes the border and retains full card content");borderSlider.Value=6;main.UpdateLayout();check(Math.Abs(coverSurface.ActualWidth-contentWidth)<.01&&Math.Abs(coverSurface.ActualHeight-contentHeight)<.01&&Math.Abs(originalCard.ActualWidth-contentWidth-12)<.01&&Math.Abs(originalCard.ActualHeight-borderlessHeight-12)<.01,"border grows outward on all sides without reducing image or content size");borderSlider.Value=3;spacingSlider.Value=32;main.UpdateLayout();check(ReferenceEquals(originalCard,main.cards.Children[0])&&originalCard.Margin.Right==32&&originalCard.ActualWidth==222,"border and spacing update the existing card");
   library.Entries.Add(new Entry{Title="Second anime",Media="Anime",Status="Completed"});library.Entries.Add(new Entry{Title="Only game",Media="Game",Status="Planned"});main.Refresh();main.SetGroup("Media");main.SetEntrySize(.5);main.UpdateLayout();var animeBlock=(StackPanel)((Border)main.groupedCards.Children[0]).Child;var animeCards=(WrapPanel)animeBlock.Children[2];var firstCard=(Border)animeCards.Children[0];var secondCard=(Border)animeCards.Children[1];var firstBounds=firstCard.TransformToAncestor(animeCards).TransformBounds(new Rect(firstCard.RenderSize));var secondBounds=secondCard.TransformToAncestor(animeCards).TransformBounds(new Rect(secondCard.RenderSize));check(Math.Abs(secondBounds.Y-firstBounds.Y)<.01&&Math.Abs(secondBounds.Left-firstBounds.Right-32)<.01,"small grouped covers share a row with the actual requested gap");main.SetEntrySize(1.15);main.UpdateLayout();check(Math.Abs(secondCard.TranslatePoint(new Point(),animeCards).Y-firstCard.TranslatePoint(new Point(),animeCards).Y)<.01,"larger grouped covers retain correct slot widths");main.SetEntrySize(1);main.UpdateLayout();ReviewTests.Pump(80);Program.CaptureVisual(main,Path.Combine(root,"covers-outward-border.png"));
   main.SetView("List");main.UpdateLayout();var rows=main.table.Items.Cast<EntryRow>().ToList();check(rows.Count(r=>r.HasPrevious)==1&&rows.All(r=>r.SeparatorThickness.Bottom==0)&&rows.Where(r=>!r.HasPrevious).All(r=>r.SeparatorThickness.Top==0),"row separators exist only between entries in each group");var openText=TrialVisuals<TextBlock>(main.table).First(t=>t.Text=="Open");check(openText.VerticalAlignment==VerticalAlignment.Center&&Math.Abs(openText.FontSize-main.RowFor(library.Entries[0].Id).Text12)<.01,"Open text is smaller and vertically centered");ReviewTests.Pump(80);Program.CaptureVisual(main,Path.Combine(root,"list-group-lines.png"));Program.CaptureVisual(TrialVisuals<Button>(main.table).First(button=>System.Windows.Automation.AutomationProperties.GetName(button)=="Open"),Path.Combine(root,"list-open-button.png"));
   main.SetFilters("Only game",Logic.Media,Logic.States);main.UpdateLayout();check(main.table.Items.Count==1&&!main.table.Items.Cast<EntryRow>().Single().HasPrevious,"filtered singleton has no row separator");main.SetFilters("",Logic.Media,Logic.States);main.SetGroup("None");main.UpdateLayout();check(main.table.Items.Cast<EntryRow>().Count(r=>r.HasPrevious)==2,"ungrouped lists separate only neighboring entries");main.SetGroup("Media");hideGroups.IsChecked=true;hideLines.IsChecked=true;
   var mediaColors=checks.Single(c=>Convert.ToString(c.Content)=="Use media colors for media names");check(!main.ColoredListMedia,"list media colors are off for old preferences");var sampleRow=main.RowFor(library.Entries[0].Id);var rowStyle=main.table.ItemContainerStyle;mediaColors.IsChecked=true;main.UpdateLayout();var mediaText=TrialVisuals<TextBlock>(main.table).First(t=>ReferenceEquals(t.DataContext,sampleRow)&&t.Text==sampleRow.Media);check(ReferenceEquals(mediaText.Foreground,UI.MediaColor(sampleRow.Media))&&ReferenceEquals(sampleRow,main.RowFor(sampleRow.Item.Id))&&ReferenceEquals(rowStyle,main.table.ItemContainerStyle),"list media names recolor existing rows without rebuilding");ThemeColors.Apply(new[]{new ColorSetting{Key="#914B53",Hex="#DDAACC"}});check(((SolidColorBrush)mediaText.Foreground).Color.ToString()=="#FFDDAACC","media names follow live palette edits");ThemeColors.Apply(null);mediaColors.IsChecked=false;main.UpdateLayout();check(ReferenceEquals(mediaText.Foreground,UI.Muted),"turning media colors off restores secondary text");mediaColors.IsChecked=true;Program.CaptureVisual(main,Path.Combine(root,"list-media-colors.png"));
   var listLabels=checks.Single(c=>Convert.ToString(c.Content)=="Use label style");
   var mediaLabel=checks.Single(c=>Convert.ToString(c.Content)=="Media");
   var spacing=OptionTestTools.Find<Slider>(options).Single(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="Vertical entry spacing"&&Convert.ToString(((FrameworkElement)s.Parent).Tag)=="SettingsSection:List/Layout");
   var opacity=OptionTestTools.Find<Slider>(options).Single(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="Label background opacity");
   var size=OptionTestTools.Find<Slider>(options).Single(s=>System.Windows.Automation.AutomationProperties.GetName(s)=="Label background size");
   var labelOptions=(UIElement)size.Parent;
   var mediaBadge=(Border)mediaText.Parent;
   check(listLabels.IsChecked==false&&labelOptions.Visibility==Visibility.Collapsed&&spacing.Value==0&&mediaBadge.Background==null&&opacity.Value==1&&size.Value==1,"new List settings preserve the old appearance");
   listLabels.IsChecked=true;main.UpdateLayout();
   check(labelOptions.Visibility==Visibility.Visible&&ReferenceEquals(mediaBadge.Background,UI.MediaColor(sampleRow.Media)),"enabling labels exposes field choices and uses the media palette");
   var statusBadge=TrialVisuals<Border>(main.table).First(b=>b.Name=="LabelStatus"&&ReferenceEquals(b.DataContext,sampleRow));
   check(ReferenceEquals(statusBadge.Background,ThemeColors.StatusBackground(sampleRow.Status)),"status uses its label background");
   ThemeColors.Apply(new[]{new ColorSetting{Key="#914B53",Hex="#151515"}});
   check(ReferenceEquals(mediaText.Foreground,Brushes.White),"dark label uses white text");
   ThemeColors.Apply(new[]{new ColorSetting{Key="#914B53",Hex="#F0F0F0"}});
   check(ReferenceEquals(mediaText.Foreground,Brushes.Black),"light label uses black text after a live palette edit");
   double labelHeight=mediaBadge.ActualHeight,mediaFontSize=mediaText.FontSize;
   opacity.Value=.1;main.UpdateLayout();
   check(Math.Abs(mediaBadge.Background.Opacity-.1)<.001&&mediaText.Opacity==1&&ReferenceEquals(mediaText.Foreground,Brushes.White),"opacity affects only the background and contrast accounts for the List surface");
   size.Value=1.5;main.UpdateLayout();
   check(mediaBadge.Padding==new Thickness(9,3,9,3)&&mediaBadge.ActualHeight>labelHeight&&mediaText.FontSize==mediaFontSize,"background size changes padding without scaling text");
   ThemeColors.Apply(null);
   mediaLabel.IsChecked=false;main.UpdateLayout();
   check(mediaBadge.Background==null&&ReferenceEquals(mediaText.Foreground,UI.MediaColor(sampleRow.Media))&&statusBadge.Background!=null,"disabling the media label preserves its original text color and the status label");
   listLabels.IsChecked=false;main.UpdateLayout();
   check(statusBadge.Background==null&&labelOptions.Visibility==Visibility.Collapsed,"disabling labels restores plain cells");
   listLabels.IsChecked=true;main.UpdateLayout();
   check(mediaLabel.IsChecked==false&&mediaBadge.Background==null&&statusBadge.Background!=null,"enabling labels restores the saved field selection");
   var spacedRows=main.table.Items.Cast<EntryRow>().ToList();
   var followingRow=spacedRows.Single(r=>r.HasPrevious);
   var followingContainer=(ListViewItem)main.table.ItemContainerGenerator.ContainerFromItem(followingRow);
   var precedingContainer=(ListViewItem)main.table.ItemContainerGenerator.ContainerFromItem(spacedRows[spacedRows.IndexOf(followingRow)-1]);
   double previousOffset=followingContainer.TranslatePoint(new Point(),main.table).Y,oldHeight=followingContainer.ActualHeight;
   spacing.Value=20;main.UpdateLayout();
   check(followingContainer.Margin.Top==20&&spacedRows.Where(r=>!r.HasPrevious).All(r=>r.RowSpacing.Top==0),"spacing applies only between entries inside a group");
   check(Math.Abs(followingContainer.TranslatePoint(new Point(),main.table).Y-previousOffset-20)<1&&Math.Abs(followingContainer.ActualHeight-oldHeight)<1,"vertical spacing moves the row without resizing it");
   hideLines.IsChecked=false;main.UpdateLayout();
   var separator=(Border)followingContainer.Template.FindName("row",followingContainer);
   double gapStart=precedingContainer.TranslatePoint(new Point(0,precedingContainer.ActualHeight),main.table).Y;
   double gapEnd=followingContainer.TranslatePoint(new Point(),main.table).Y;
   double separatorTop=separator.TranslatePoint(new Point(),main.table).Y;
   check(Math.Abs(separatorTop-(gapStart+gapEnd)/2)<1&&ReferenceEquals(separator.BorderBrush,UI.Brush("RowSeparator")),"rendered separator sits midway between adjacent rows");
   Program.CaptureVisual(main,Path.Combine(root,"list-labels.png"));
   hideLines.IsChecked=true;main.UpdateLayout();
   CheckCoverCustomization(main,options,library.Entries[0],root,check);
   OptionsStore.Save(main.CurrentSettings());options.Close();main.Close();var reopened=new MainWindow(library);reopened.Show();reopened.UpdateLayout();check(reopened.ColoredGroupNames&&reopened.TwoLineCoverTitles&&reopened.ListCoverScale==1.5&&reopened.GroupLabelStyle&&reopened.HideListSeparators,"all layout settings persist on reopen");check(reopened.CoverGroupFontScale==1.4&&reopened.ListGroupFontScale==.8,"both group name sizes persist on reopen");check(reopened.HideGroupSeparators&&reopened.ColoredGroupSeparators&&reopened.CoverBorderWidth==3&&reopened.CoverHorizontalSpacing==32,"separator colors, visibility, border and spacing preferences persist");check(reopened.ColoredListMedia&&reopened.table.Items.Cast<EntryRow>().All(r=>ReferenceEquals(r.MediaBrush,UI.MediaColor(r.Media))),"list media color option persists across restart");
   check(reopened.ListLabelStyle&&!reopened.ListLabelEnabled(ListLabelFields.Media)&&reopened.ListLabelEnabled(ListLabelFields.Status)&&reopened.ListVerticalSpacing==20&&Math.Abs(reopened.ListLabelOpacity-.1)<.001&&reopened.ListLabelSize==1.5,"labels, per-field selections, opacity, size and spacing persist on reopen");
   check(reopened.LaunchFromCover&&reopened.CoverVerticalSpacing==36&&Math.Abs(reopened.CoverBackgroundOpacity-.45)<.001&&reopened.CoverMediaPosition==CoverLabelPosition.BottomRight&&reopened.CoverStatusPosition==CoverLabelPosition.BottomRight&&!reopened.CoverDetailVisible(CoverDetailFields.Score),"cover customization persists across restart");
   reopened.Close();
   File.WriteAllText(Path.Combine(root,"settings-extras-results.txt"),"PASS: "+count+" grouping, title, thumbnail and persistence checks");return 0;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"settings-extras-results.txt"),ex.ToString());return 1;}finally{ThemeColors.Apply(null);}
 }
 static void CheckCoverCustomization(MainWindow main,Window options,Entry entry,string root,Action<bool,string> check){
  main.SetView("Covers");main.SetGroup("None");main.UpdateLayout();
  Func<CoverCard> card=()=>main.coverCards[entry];
  Func<string,CheckBox> toggle=name=>OptionTestTools.Find<CheckBox>(options).Single(c=>Convert.ToString(c.Content)==name);
  Func<string,Slider> slider=name=>OptionTestTools.Find<Slider>(options).Single(s=>
   System.Windows.Automation.AutomationProperties.GetName(s)==name&&Convert.ToString(((FrameworkElement)s.Parent).Tag)=="SettingsSection:Covers/Layout");
  Func<string,ComboBox> combo=name=>OptionTestTools.Find<ComboBox>(options).Single(c=>System.Windows.Automation.AutomationProperties.GetName(c)==name);
  Func<string,Button> link=name=>TrialVisuals<Button>(card()).Single(b=>Convert.ToString(b.Tag)==name);
  var original=card();
  check(!main.LaunchFromCover&&original.Margin.Bottom==24&&original.Background.Opacity==1&&original.StatusBadge==null,"old preferences retain the Covers appearance and actions");
  slider("Vertical entry spacing").Value=36;
  slider("Card background opacity").Value=.45;
  main.UpdateLayout();
  check(ReferenceEquals(original,card())&&card().Margin.Bottom==36&&card().Margin.Right==main.CoverHorizontalSpacing,"vertical spacing updates existing cards independently of horizontal spacing");
  check(Math.Abs(card().Background.Opacity-.45)<.001&&card().Opacity==1&&card().MediaBadge.Background.Opacity==1,"only the card background becomes translucent");
  ThemeColors.Apply(new[]{new ColorSetting{Key="CardBackground",Hex="#123456"}});
  check(((SolidColorBrush)card().Background).Color.ToString()=="#FF123456","translucent card background still follows the theme");
  ThemeColors.Apply(null);
  combo("Media label position").SelectedItem="Bottom right";
  combo("Status label position").SelectedItem="Bottom right";main.UpdateLayout();
  var slot=(StackPanel)card().MediaBadge.Parent;
  check(slot.HorizontalAlignment==HorizontalAlignment.Right&&slot.VerticalAlignment==VerticalAlignment.Bottom&&ReferenceEquals(slot,card().StatusBadge.Parent)&&card().StatusBadge.TranslatePoint(new Point(),slot).Y>=card().MediaBadge.ActualHeight,"labels share a corner without overlapping");
  var placeholderTitle=TrialVisuals<TextBlock>(card()).Single(t=>t.Text==entry.Title&&t.FontSize==24);
  var imageArea=(Grid)slot.Parent;
  check(placeholderTitle.TranslatePoint(new Point(0,placeholderTitle.ActualHeight),imageArea).Y<slot.TranslatePoint(new Point(),imageArea).Y,"the placeholder title stays clear of bottom labels");
  toggle("Show status").IsChecked=false;toggle("Show score").IsChecked=false;toggle("Show progress").IsChecked=false;toggle("Show notes").IsChecked=false;main.UpdateLayout();
  check(card().StatusBadge==null&&card().ProgressLine==null&&!TrialVisuals<TextBlock>(card()).Any(t=>t.Text=="8.5")&&!TrialVisuals<Border>(card()).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Notes"),"visible information options hide their own fields");
  toggle("Show status").IsChecked=true;toggle("Show progress").IsChecked=true;toggle("Show notes").IsChecked=true;
  toggle("Click cover to launch and title to edit").IsChecked=true;main.UpdateLayout();
  var open=link("CoverOpenLink");
  var edit=link("CoverTitleLink");
  check(open.IsEnabled&&open.ActualHeight==CoverFraming.CardHeight&&edit.IsEnabled,"cover and title provide independent, keyboard-accessible buttons");
  edit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));main.UpdateLayout();
  check(main.inlineEditor!=null,"the title opens the shared entry editor");
  main.CloseInline(false);
  string marker=Path.Combine(root,"direct-cover-launch.txt");
  entry.TargetType="Program or file";entry.Target=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
  entry.Arguments="--marker \""+marker+"\"";
  link("CoverOpenLink").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  for(int i=0;i<20&&!File.Exists(marker);i++)ReviewTests.Pump(100);
  check(File.Exists(marker)&&entry.LastOpened.HasValue&&main.inlineEditor==null,"clicking the cover launches the entry and records its timestamp");
  toggle("Show title").IsChecked=false;main.UpdateLayout();
  check(!TrialVisuals<TextBlock>(card()).Any(t=>t.Text==entry.Title)&&link("CoverEditFallback").IsVisible,"hidden title leaves a reachable Edit action");
  main.BeginBulk();main.UpdateLayout();
  check(!TrialVisuals<Button>(card()).Any(b=>Convert.ToString(b.Tag)=="CoverOpenLink"),"bulk selection suppresses direct launching");
  main.EndBulk();toggle("Show title").IsChecked=true;main.UpdateLayout();
  Program.CaptureVisual(main,Path.Combine(root,"covers-customization.png"));
  main.SetView("List");main.SetGroup("Media");main.UpdateLayout();
 }
 bool launchFromCover;
 CoverDetailFields coverDetails=CoverDetailFields.All;
 CoverLabelPosition coverMediaPosition=CoverLabelPosition.TopLeft,coverStatusPosition=CoverLabelPosition.BelowTitle;
 double coverVerticalSpacing=24,coverBackgroundOpacity=1;
 SolidColorBrush coverBackground;
 internal bool LaunchFromCover{
  get{return launchFromCover;}
  set{if(launchFromCover==value)return;launchFromCover=value;RefreshCoverPresentation();}
 }
 internal bool CoverDetailVisible(CoverDetailFields field){return (coverDetails&field)==field;}
 internal void SetCoverDetailVisible(CoverDetailFields field,bool visible){
  var updated=visible?coverDetails|field:coverDetails&~field;
  if(coverDetails==updated)return;
  coverDetails=updated;
  RefreshCoverPresentation();
 }
 internal CoverLabelPosition CoverMediaPosition{
  get{return coverMediaPosition;}
  set{if(coverMediaPosition==value)return;coverMediaPosition=value;RefreshCoverPresentation();}
 }
 internal CoverLabelPosition CoverStatusPosition{
  get{return coverStatusPosition;}
  set{if(coverStatusPosition==value)return;coverStatusPosition=value;RefreshCoverPresentation();}
 }
 void RefreshCoverPresentation(){coverCards.Clear();if(currentView=="Covers")Refresh();else ScheduleSettings();}
 internal double CoverVerticalSpacing{
  get{return coverVerticalSpacing;}
  set{
   coverVerticalSpacing=CoverFraming.Clamp(value,0,64,24);
   foreach(var card in coverCards.Values)card.Margin=CoverCardMargin;
   ScheduleSettings();
  }
 }
 Thickness CoverCardMargin{get{return new Thickness(0,0,coverHorizontalSpacing,coverVerticalSpacing);}}
 internal double CoverBackgroundOpacity{
  get{return coverBackgroundOpacity;}
  set{
   coverBackgroundOpacity=CoverFraming.Clamp(value,0,1,1);
   if(coverBackground!=null)coverBackground.Opacity=coverBackgroundOpacity;
   ScheduleSettings();
  }
 }
 Brush CoverBackground(){
  if(coverBackground==null){
   coverBackground=new SolidColorBrush{Opacity=coverBackgroundOpacity};
   BindingOperations.SetBinding(coverBackground,SolidColorBrush.ColorProperty,new Binding("Color"){Source=UI.Brush("CardBackground")});
  }
  return coverBackground;
 }
 static void PlaceCoverLabel(Grid cover,Border badge,CoverLabelPosition position){
  var slot=cover.Children.OfType<StackPanel>().FirstOrDefault(panel=>Equals(panel.Tag,position));
  if(slot==null){
   bool right=position==CoverLabelPosition.TopRight||position==CoverLabelPosition.BottomRight;
   bool bottom=position==CoverLabelPosition.BottomLeft||position==CoverLabelPosition.BottomRight;
   slot=new StackPanel{Tag=position,IsHitTestVisible=false,Margin=new Thickness(10),
    HorizontalAlignment=right?HorizontalAlignment.Right:HorizontalAlignment.Left,
    VerticalAlignment=bottom?VerticalAlignment.Bottom:VerticalAlignment.Top};
   cover.Children.Add(slot);
  }
  badge.HorizontalAlignment=slot.HorizontalAlignment;
  slot.Children.Add(badge);
 }
 static Button CoverLink(string name,Action action){
  var button=new Button{ToolTip=name};
  button.SetResourceReference(FrameworkElement.StyleProperty,"EntryLink");
  System.Windows.Automation.AutomationProperties.SetName(button,name);
  button.Click+=(sender,args)=>action();
  return button;
 }
 bool listLabelStyle;
 ListLabelFields listLabelFields=ListLabelFields.All;
 double listVerticalSpacing,listLabelOpacity=1,listLabelSize=1;
 Thickness ListLabelPadding{get{return new Thickness(6*listLabelSize,2*listLabelSize,6*listLabelSize,2*listLabelSize);}}
 internal double ListLabelOpacity{
  get{return listLabelOpacity;}
  set{
   listLabelOpacity=CoverFraming.Clamp(value,0,1,1);
   if(table!=null)foreach(var row in table.Items.OfType<EntryRow>())row.LabelOpacity=listLabelOpacity;
   ScheduleSettings();
  }
 }
 internal double ListLabelSize{
  get{return listLabelSize;}
  set{
   listLabelSize=CoverFraming.Clamp(value,.5,2,1);
   if(table!=null)foreach(var row in table.Items.OfType<EntryRow>())row.LabelPadding=ListLabelPadding;
   ScheduleSettings();
  }
 }
 ListLabelFields ActiveListLabels{get{return listLabelStyle?listLabelFields:ListLabelFields.None;}}
 internal bool ListLabelStyle{
  get{return listLabelStyle;}
  set{if(listLabelStyle==value)return;listLabelStyle=value;UpdateListLabels();}
 }
 internal bool ListLabelEnabled(ListLabelFields field){return (listLabelFields&field)!=0;}
 internal void SetListLabelEnabled(ListLabelFields field,bool enabled){
  listLabelFields=enabled?listLabelFields|field:listLabelFields&~field;
  UpdateListLabels();
 }
 void UpdateListLabels(){
  if(table!=null)foreach(var row in table.Items.OfType<EntryRow>())row.LabelFields=ActiveListLabels;
  ScheduleSettings();
 }
 internal double ListVerticalSpacing{
  get{return listVerticalSpacing;}
  set{
   listVerticalSpacing=CoverFraming.Clamp(value,0,64,0);
   if(table!=null)foreach(var row in table.Items.OfType<EntryRow>())row.ListSpacing=listVerticalSpacing;
   ScheduleSettings();
  }
 }
 static string ListLabel(string field,string content,string alignment="Left"){
  return "<Border x:Name='Label"+field+"' HorizontalAlignment='"+alignment+"' VerticalAlignment='Center'>"+content+"</Border>";
 }
 static string ListLabelTrigger(string field,string background,string iconProperty=null){
  string badge="Label"+field;
  string contrast="<Setter.Value><MultiBinding Converter='{StaticResource LabelContrast}'>"
   +"<Binding Path='Background.Color' ElementName='"+badge+"'/><Binding Path='Background.Opacity' ElementName='"+badge+"'/>"
   +"<Binding Path='Color' Source='{StaticResource ColorListBackground}'/></MultiBinding></Setter.Value>";
  string foreground=field=="Notes"?"":"<Setter TargetName='Text"+field+"' Property='Foreground'>"+contrast+"</Setter>";
  string icon=iconProperty==null?"":"<Setter TargetName='Icon"+field+"' Property='"+iconProperty+"'>"+contrast+"</Setter>";
  return "<DataTrigger Binding='{Binding Path=["+field+"]}' Value='True'>"
   +"<Setter TargetName='"+badge+"' Property='Tag' Value='"+background+"'/>"
   +"<Setter TargetName='"+badge+"' Property='Background'><Setter.Value><MultiBinding Converter='{StaticResource LabelBackground}'>"
   +"<Binding Path='Tag' ElementName='"+badge+"'/><Binding Path='Tag.Color' ElementName='"+badge+"'/>"
   +"<Binding Path='LabelOpacity'/></MultiBinding></Setter.Value></Setter>"
   +"<Setter TargetName='"+badge+"' Property='CornerRadius' Value='4'/>"
   +"<Setter TargetName='"+badge+"' Property='Padding' Value='{Binding LabelPadding}'/>"+foreground+icon+"</DataTrigger>";
 }
 bool coloredListMedia;
 internal bool ColoredListMedia{get{return coloredListMedia;}set{coloredListMedia=value;if(table!=null)foreach(var row in table.Items.OfType<EntryRow>())row.SetMediaColors(value);ScheduleSettings();}}
 bool coloredGroupNames,twoLineCoverTitles,groupLabelStyle,hideListSeparators,hideGroupSeparators,coloredGroupSeparators;double coverBorderWidth=1,coverHorizontalSpacing=16;
 internal bool HideGroupSeparators{get{return hideGroupSeparators;}set{hideGroupSeparators=value;UpdateGroupSeparators();ScheduleSettings();}}
 internal bool ColoredGroupSeparators{get{return coloredGroupSeparators;}set{coloredGroupSeparators=value;UpdateGroupSeparators();ScheduleSettings();}}
 internal double CoverBorderWidth{get{return coverBorderWidth;}set{coverBorderWidth=CoverFraming.Clamp(value,0,6,1);ApplySize();ScheduleSettings();}}
 internal double CoverHorizontalSpacing{get{return coverHorizontalSpacing;}set{coverHorizontalSpacing=CoverFraming.Clamp(value,0,64,16);ApplySize();ScheduleSettings();}}
 Brush GroupSeparatorColor(string name){return !coloredGroupSeparators?UI.GroupLine:Convert.ToString(groupBy.SelectedItem)=="Media"?UI.MediaColor(name):UI.StatusColor(name);}
 Brush ListGroupSeparatorBrush(string name){return hideGroupSeparators||hideListSeparators?Brushes.Transparent:GroupSeparatorColor(name);}
 void UpdateGroupSeparators(){foreach(var line in TrialVisuals<Border>(groupedCards).Where(b=>Convert.ToString(b.Tag)=="CoverGroupSeparator")){line.Visibility=hideGroupSeparators?Visibility.Collapsed:Visibility.Visible;line.Background=GroupSeparatorColor(Convert.ToString(line.DataContext));}if(table!=null)UpdateListSeparators(table);}
double listCoverScale=1,coverGroupFontScale=1,listGroupFontScale=1;
 internal double CoverGroupFontScale{get{return coverGroupFontScale;}set{coverGroupFontScale=ValidScale(value,.5,2);foreach(var heading in TrialVisuals<TextBlock>(groupedCards).Where(t=>Convert.ToString(t.Tag)=="GroupHeading"))heading.FontSize=18*coverGroupFontScale;ScheduleSettings();}}
 internal double ListGroupFontScale{get{return listGroupFontScale;}set{listGroupFontScale=ValidScale(value,.5,2);if(table!=null)table.Resources["ListGroupFontSize"]=18*listGroupFontScale;ScheduleSettings();}}
 internal bool GroupLabelStyle{get{return groupLabelStyle;}set{if(groupLabelStyle==value)return;groupLabelStyle=value;RefreshGroupAppearance();}}
 internal bool HideListSeparators{get{return hideListSeparators;}set{hideListSeparators=value;if(table!=null)UpdateListSeparators(table);ScheduleSettings();}}
 internal bool ColoredGroupNames{get{return coloredGroupNames;}set{if(coloredGroupNames==value)return;coloredGroupNames=value;RefreshGroupAppearance();}}
 internal bool TwoLineCoverTitles{get{return twoLineCoverTitles;}set{if(twoLineCoverTitles==value)return;twoLineCoverTitles=value;Refresh();}}
 internal double ListCoverScale{get{return listCoverScale;}set{listCoverScale=ValidScale(value,.5,1.5);RequestEntryResize();ScheduleSettings();}}
 Brush GroupHeadingColor(string name){return !coloredGroupNames?UI.Brush("GroupTitle"):Convert.ToString(groupBy.SelectedItem)=="Media"?UI.Brush("MediaGroup"+name):UI.StatusColor(name);}
 bool LabelGroups{get{return coloredGroupNames&&groupLabelStyle;}}
 void RefreshGroupAppearance(){coverGrouping=null;if(table!=null){table.GroupStyle.Clear();table.GroupStyle.Add(CreateGroupStyle());}Refresh();}
 Brush GroupHeadingForeground(string name){return LabelGroups?(ThemeColors.LabelText(name,Convert.ToString(groupBy.SelectedItem)=="Media")):GroupHeadingColor(name);}
 Brush GroupHeadingBackground(string name){return LabelGroups?(Convert.ToString(groupBy.SelectedItem)=="Media"?UI.MediaColor(name):ThemeColors.StatusBackground(name)):Brushes.Transparent;}
 FrameworkElement CreateCoverGroupHeading(string name){var heading=UI.Label(name,18*coverGroupFontScale,GroupHeadingForeground(name));heading.Tag="GroupHeading";heading.SetResourceReference(TextBlock.FontFamilyProperty,"TitleFont");return new Border{Child=heading,Background=GroupHeadingBackground(name),Padding=LabelGroups?new Thickness(10,5,10,5):new Thickness(0),CornerRadius=new CornerRadius(4),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,4,0,8)};}
 void UpdateListSeparators(ListView list){UpdateListHeaderBackground(list);list.Resources["ListGroupFontSize"]=18*listGroupFontScale;list.Resources["ListRowSeparator"]=hideListSeparators?Brushes.Transparent:UI.Brush("RowSeparator");list.Resources["ListGroupSeparator"]=hideListSeparators||hideGroupSeparators?Brushes.Transparent:UI.GroupLine;list.Resources["ListHeaderSeparator"]=hideListSeparators?Brushes.Transparent:UI.Line;list.Resources["ListHeaderThickness"]=hideListSeparators?new Thickness(0):new Thickness(0,0,1,1);foreach(var line in TrialVisuals<Border>(list).Where(b=>Convert.ToString(b.Tag)=="ListGroupSeparator")){var group=line.DataContext as CollectionViewGroup;if(group!=null)line.BorderBrush=ListGroupSeparatorBrush(Convert.ToString(group.Name));}}
 GroupStyle CreateGroupStyle(){
  var heading=new FrameworkElementFactory(typeof(TextBlock));heading.SetBinding(TextBlock.TextProperty,new Binding("Name"));heading.SetBinding(TextBlock.ForegroundProperty,new Binding("Name"){Converter=new GroupHeadingBrushConverter(GroupHeadingForeground)});heading.SetResourceReference(TextBlock.FontFamilyProperty,"TitleFont");heading.SetResourceReference(TextBlock.FontSizeProperty,"ListGroupFontSize");heading.SetValue(FrameworkElement.TagProperty,"GroupHeading");
  var badge=new FrameworkElementFactory(typeof(Border));badge.SetBinding(Border.BackgroundProperty,new Binding("Name"){Converter=new GroupHeadingBrushConverter(GroupHeadingBackground)});badge.SetValue(Border.CornerRadiusProperty,new CornerRadius(4));badge.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);badge.SetValue(Border.PaddingProperty,LabelGroups?new Thickness(10,5,10,5):new Thickness(0));badge.AppendChild(heading);
  var border=new FrameworkElementFactory(typeof(Border));border.SetValue(FrameworkElement.TagProperty,"ListGroupSeparator");border.SetBinding(Border.BorderBrushProperty,new Binding("Name"){Converter=new GroupHeadingBrushConverter(ListGroupSeparatorBrush)});border.SetValue(Border.BorderThicknessProperty,new Thickness(0,0,0,1));border.SetValue(FrameworkElement.MarginProperty,new Thickness(12,16,12,8));border.SetValue(Border.PaddingProperty,new Thickness(0,0,0,8));border.AppendChild(badge);
  var stack=new FrameworkElementFactory(typeof(StackPanel));stack.AppendChild(border);stack.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));
  var style=new Style(typeof(GroupItem));style.Setters.Add(new Setter(Control.TemplateProperty,new ControlTemplate(typeof(GroupItem)){VisualTree=stack}));return new GroupStyle{ContainerStyle=style};
 }
 double MinimumColumnWidth(int index){return columnMinimum[index]*ColumnScale+(index==0?CoverFraming.ListWidth*Math.Max(0,listCoverScale-1)*listScale:0);}
 internal void TrackSizeSlider(Slider slider){slider.AddHandler(Thumb.DragStartedEvent,new DragStartedEventHandler((s,e)=>draggingSize=true));slider.AddHandler(Thumb.DragCompletedEvent,new DragCompletedEventHandler((s,e)=>{draggingSize=false;FlushEntryResize();}));}
}
}
