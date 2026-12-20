using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BacklauncherApp {
public static class ThemeFonts {
 public const string DefaultTitles="Georgia",DefaultInterface="Segoe UI";
 public static readonly string[] Choices={"Georgia","Constantia","Cambria","Candara","Corbel","Calibri","Segoe UI"};
 public static string Titles{get;private set;}
 public static string Interface{get;private set;}
 static string Normalize(string value,string fallback){return Choices.FirstOrDefault(f=>string.Equals(f,value,StringComparison.OrdinalIgnoreCase))??fallback;}
 public static void Apply(string titles,string other){
  Titles=Normalize(titles,DefaultTitles);Interface=Normalize(other,DefaultInterface);
  Application.Current.Resources["TitleFont"]=new FontFamily(Titles);
  Application.Current.Resources["InterfaceFont"]=new FontFamily(Interface);
 }
}
public static class FontsContent {
 public static FrameworkElement Build(Window owner){
  var root=new StackPanel{Margin=new Thickness(14)};
  var titleFonts=Selector(root,"Titles",ThemeFonts.Titles);
  var titlePreview=UI.Serif("Frieren · A new story",24);titlePreview.Margin=new Thickness(0,12,0,24);root.Children.Add(titlePreview);
  var interfaceFonts=Selector(root,"Interface text",ThemeFonts.Interface);
  var textPreview=UI.Label("In progress · Chapters 12 / 28\nNotes, dates, menus and buttons. Á é ñ",14,UI.Text);textPreview.Margin=new Thickness(0,12,0,24);root.Children.Add(textPreview);
  Action preview=()=>{titlePreview.FontFamily=new FontFamily((string)titleFonts.SelectedItem);textPreview.FontFamily=new FontFamily((string)interfaceFonts.SelectedItem);};
  titleFonts.SelectionChanged+=(s,e)=>preview();interfaceFonts.SelectionChanged+=(s,e)=>preview();preview();
  var status=UI.Label("",12,UI.Muted);status.Visibility=Visibility.Collapsed;root.Children.Add(status);
  var buttons=new WrapPanel{Margin=new Thickness(0,14,0,0)};root.Children.Add(buttons);
  buttons.Children.Add(UI.Button("Apply fonts",()=>{
   try{var main=owner.Owner as MainWindow;var settings=main==null?OptionsStore.Load():main.CurrentSettings();settings.TitleFontFamily=(string)titleFonts.SelectedItem;settings.InterfaceFontFamily=(string)interfaceFonts.SelectedItem;OptionsStore.Save(settings);ThemeFonts.Apply(settings.TitleFontFamily,settings.InterfaceFontFamily);status.Text="Fonts saved.";status.Visibility=Visibility.Visible;}
   catch(Exception ex){UI.Error(owner,"Could not save fonts.\n\n"+ex.Message);}
  },true));
  buttons.Children.Add(UI.Button("Restore defaults",()=>{titleFonts.SelectedItem=ThemeFonts.DefaultTitles;interfaceFonts.SelectedItem=ThemeFonts.DefaultInterface;status.Text="";status.Visibility=Visibility.Collapsed;}));
  return new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 }
 static ComboBox Selector(Panel root,string name,string selected){var label=UI.Label(name,13,UI.Text);label.Margin=new Thickness(0,20,0,7);root.Children.Add(label);var combo=UI.Combo(ThemeFonts.Choices,selected);combo.Margin=new Thickness(0);System.Windows.Automation.AutomationProperties.SetName(combo,name+" font");root.Children.Add(combo);return combo;}
 static IEnumerable<T> Visuals<T>(DependencyObject root) where T:DependencyObject{var item=root as T;if(item!=null)yield return item;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var child in Visuals<T>(VisualTreeHelper.GetChild(root,i)))yield return child;}
 public static int Test(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;int count=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
  try{
   ThemeFonts.Apply("Unknown font",null);check(ThemeFonts.Titles=="Georgia"&&ThemeFonts.Interface=="Segoe UI","invalid or old preferences use defaults");
   var entry=new Entry{Title="Font fixture",Media="Anime",Progress=12,Total=28,Status="In progress"};var main=new MainWindow(new Library{Entries=new List<Entry>{entry}});main.Show();main.UpdateLayout();
   var coverTitle=Visuals<TextBlock>(main).First(t=>t.Text==entry.Title);check(coverTitle.FontFamily.Source=="Georgia","cover titles default to Georgia");
   var options=new AboutWindow{Owner=main};options.Show();options.UpdateLayout();var tabs=Visuals<TabControl>(options).Single();OptionTestTools.Select(options,"Font");options.UpdateLayout();
   var titles=Visuals<ComboBox>(options).First(c=>System.Windows.Automation.AutomationProperties.GetName(c)=="Titles font");var other=Visuals<ComboBox>(options).First(c=>System.Windows.Automation.AutomationProperties.GetName(c)=="Interface text font");
   check(!Visuals<TextBlock>(options).Any(t=>t.Text.StartsWith("Choose fonts separately")||t.Text.StartsWith("Choose Apply fonts")),"Font has no instructional taglines");
   check(titles.Items.Cast<string>().SequenceEqual(ThemeFonts.Choices)&&other.Items.Count==7,"both selectors offer all seven system fonts");
   titles.SelectedItem="Constantia";other.SelectedItem="Corbel";options.UpdateLayout();check(coverTitle.FontFamily.Source=="Georgia","preview does not apply unsaved draft");
   Visuals<Button>(options).First(b=>Convert.ToString(b.Content)=="Apply fonts").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));options.UpdateLayout();main.UpdateLayout();
   check(coverTitle.FontFamily.Source=="Constantia"&&main.FontFamily.Source=="Corbel","existing titles and interface update independently");
   main.SetView("List");main.SetGroup("Media");main.UpdateLayout();var listTitle=Visuals<TextBlock>(main).First(t=>t.Text==entry.Title);check(listTitle.FontFamily.Source=="Constantia","list titles use selected title font");
   check(Visuals<TextBlock>(main).Where(t=>t.Text=="Anime").Any(t=>t.FontFamily.Source=="Constantia"),"group headings use title font");
   OptionsStore.Save(main.CurrentSettings());ThemeFonts.Apply(null,null);var saved=OptionsStore.Load();ThemeFonts.Apply(saved.TitleFontFamily,saved.InterfaceFontFamily);check(ThemeFonts.Titles=="Constantia"&&ThemeFonts.Interface=="Corbel","ordinary preference save and reload preserve both choices");
   var reopened=new Editor(entry);reopened.Show();reopened.UpdateLayout();check(reopened.FontFamily.Source=="Corbel"&&Visuals<TextBlock>(reopened).First(t=>t.Text=="Edit entry").FontFamily.Source=="Constantia","new editor uses both saved fonts");reopened.Close();
   Program.CaptureVisual(options,Path.Combine(root,"font-options.png"));Program.CaptureVisual(main,Path.Combine(root,"font-list.png"));
   Visuals<Button>(options).First(b=>Convert.ToString(b.Content)=="Restore defaults").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(ThemeFonts.Titles=="Constantia","restore defaults remains a draft until applied");
   Visuals<Button>(options).First(b=>Convert.ToString(b.Content)=="Apply fonts").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(ThemeFonts.Titles=="Georgia"&&ThemeFonts.Interface=="Segoe UI","restore resets both fonts");
   options.Close();main.Close();File.WriteAllText(Path.Combine(root,"font-results.txt"),"PASS: "+count+" font selection, preview, UI and persistence checks");return 0;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"font-results.txt"),ex.ToString());return 1;}finally{ThemeFonts.Apply(null,null);}
 }
}
}
