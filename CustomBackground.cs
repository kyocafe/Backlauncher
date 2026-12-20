using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace BacklauncherApp {
public class BackgroundSettings {
 public string File{get;set;}public double Zoom{get;set;}public double Horizontal{get;set;}public double Vertical{get;set;}public double Opacity{get;set;}public double Dimming{get;set;}public double Blur{get;set;}
 public BackgroundSettings(){Zoom=1;Horizontal=Vertical=.5;Opacity=.65;Dimming=.35;}
 public BackgroundSettings Copy(){return (BackgroundSettings)MemberwiseClone();}
 static double Clamp(double value,double min,double max,double fallback){return double.IsNaN(value)||double.IsInfinity(value)?fallback:Math.Max(min,Math.Min(max,value));}
 public BackgroundSettings Validated(){var result=Copy();result.Zoom=Clamp(Zoom,1,3,1);result.Horizontal=Clamp(Horizontal,0,1,.5);result.Vertical=Clamp(Vertical,0,1,.5);result.Opacity=Clamp(Opacity,0,1,.65);result.Dimming=Clamp(Dimming,0,.9,.35);result.Blur=Clamp(Blur,0,30,0);if(!BackgroundFiles.ValidName(File))result.File=null;return result;}
}
public static class BackgroundFiles {
 public static bool ValidName(string name){return name!=null&&Regex.IsMatch(name,@"\Abackground-[a-f0-9]{32}\.png\z");}
 public static string PathFor(string root,string name){if(!ValidName(name))throw new IOException("Invalid background file.");return Path.Combine(root,"backgrounds",name);}
 public static BitmapSource Load(string root,string name){return CoverFiles.Image(System.IO.File.ReadAllBytes(PathFor(root,name)),2560,true);}
 public static void Delete(string root,string name){if(!ValidName(name))return;try{System.IO.File.Delete(PathFor(root,name));}catch{}}
 public static BackgroundAsset Import(string root,string source){
  var info=new FileInfo(source);if(!info.Exists||info.Length>CoverFiles.MaxBytes)throw new IOException("Choose an image smaller than 20 MB.");
  var image=CoverFiles.Image(System.IO.File.ReadAllBytes(source),2560,true);string name="background-"+Guid.NewGuid().ToString("N")+".png",file=PathFor(root,name);Directory.CreateDirectory(Path.GetDirectoryName(file));
  try{var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using(var stream=System.IO.File.Create(file))encoder.Save(stream);if(new FileInfo(file).Length>CoverFiles.MaxBytes)throw new IOException("The prepared background exceeds 20 MB. Choose a smaller image.");return new BackgroundAsset{File=name,Image=image};}catch{Delete(root,name);throw;}
 }
}
public class BackgroundAsset {public string File;public BitmapSource Image;}
public class BackgroundDrawing:FrameworkElement {
 internal BitmapSource Image;internal BackgroundSettings Settings=new BackgroundSettings();
 internal static Rect Frame(Size area,Size image,BackgroundSettings settings){double scale=Math.Max(area.Width/image.Width,area.Height/image.Height)*settings.Zoom;double width=image.Width*scale,height=image.Height*scale;return new Rect((area.Width-width)*settings.Horizontal,(area.Height-height)*settings.Vertical,width,height);}
 protected override void OnRender(DrawingContext dc){base.OnRender(dc);if(Image==null||ActualWidth<=0||ActualHeight<=0)return;dc.DrawImage(Image,Frame(RenderSize,new Size(Image.PixelWidth,Image.PixelHeight),Settings));}
}
public class BackgroundSurface:Grid {
 readonly BackgroundDrawing drawing=new BackgroundDrawing{IsHitTestVisible=false};readonly Border shade=new Border{Background=Brushes.Black,IsHitTestVisible=false};
 public BackgroundSurface(){ClipToBounds=true;IsHitTestVisible=false;Children.Add(drawing);Children.Add(shade);}
 internal void Update(BitmapSource image,BackgroundSettings settings){drawing.Image=image;drawing.Settings=settings;drawing.Opacity=settings.Opacity;drawing.Effect=settings.Blur>0?new BlurEffect{Radius=settings.Blur,RenderingBias=RenderingBias.Performance}:null;shade.Opacity=settings.Dimming;Visibility=image==null?Visibility.Collapsed:Visibility.Visible;drawing.InvalidateVisual();}
}
public partial class MainWindow {
 static void WaitBackground(Task task){var timeout=DateTime.UtcNow.AddSeconds(15);while(!task.IsCompleted&&DateTime.UtcNow<timeout)ReviewTests.Pump(20);if(!task.IsCompleted)throw new Exception("Background task timed out.");task.GetAwaiter().GetResult();}
 public static int CustomBackgroundTest(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;System.Threading.SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext());int count=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
  try{
   var invalid=new BackgroundSettings{File="../biblioteca.xml",Zoom=double.NaN,Horizontal=-1,Vertical=5,Opacity=4,Dimming=3,Blur=double.PositiveInfinity}.Validated();check(invalid.File==null&&invalid.Zoom==1&&invalid.Horizontal==0&&invalid.Vertical==1&&invalid.Opacity==1&&invalid.Dimming==.9&&invalid.Blur==0,"unsafe paths and malformed preferences are sanitized");
   bool unsafePath=false;try{BackgroundFiles.PathFor(root,"../outside.png");}catch(IOException){unsafePath=true;}check(unsafePath,"background paths cannot escape managed storage");
   var frame=BackgroundDrawing.Frame(new Size(400,200),new Size(100,100),new BackgroundSettings());check(frame==new Rect(0,-100,400,400),"fill framing preserves aspect ratio and centers crop");frame=BackgroundDrawing.Frame(new Size(400,200),new Size(100,100),new BackgroundSettings{Zoom=2,Horizontal=1,Vertical=0});check(frame==new Rect(-400,0,800,800),"zoom and position frame the image without empty edges");
   string source=Path.Combine(root,"original.png");var visual=new DrawingVisual();using(var dc=visual.RenderOpen()){dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(32,110,161),Color.FromRgb(232,131,89),20),null,new Rect(0,0,1000,600));dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(172,221,235)),null,new Point(760,160),95,95);dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(30,53,80)),null,Geometry.Parse("M 0,600 L 260,180 540,600 Z M 300,600 L 730,260 1000,600 Z"));}var bitmap=new RenderTargetBitmap(1000,600,96,96,PixelFormats.Pbgra32);bitmap.Render(visual);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var stream=File.Create(source))encoder.Save(stream);
   var library=new Library();library.Entries.Add(new Entry{Title="Custom background preview",Media="Game",Status="In progress"});var main=new MainWindow(library);main.Show();main.UpdateLayout();check(main.BackgroundImage==null&&main.backgroundSurface.Visibility==Visibility.Collapsed,"old preferences keep the original background");
   WaitBackground(main.ImportBackground(source));string managed=BackgroundFiles.PathFor(root,main.backgroundOptions.File);check(File.Exists(managed)&&main.BackgroundImage!=null&&main.BackgroundImage.IsFrozen,"local background is copied, decoded and frozen");File.Delete(source);check(File.Exists(managed),"background does not depend on the original file");
   var options=new AboutWindow{Owner=main};options.Show();options.UpdateLayout();var sections=TrialVisuals<StackPanel>(options).Where(p=>Convert.ToString(p.Tag).StartsWith("SettingsSection:")).ToList();check(Convert.ToString(sections[sections.Count-2].Tag)=="SettingsSection:Custom background","Custom background is immediately above Library");var section=sections[sections.Count-2];var scroll=TrialVisuals<ScrollViewer>(options).First(v=>ReferenceEquals(v.Content,section.Parent));scroll.ScrollToVerticalOffset(section.TranslatePoint(new Point(),(UIElement)scroll.Content).Y);options.UpdateLayout();ReviewTests.Pump(80);Program.CaptureVisual(options,Path.Combine(root,"background-settings.png"));
   var sliders=TrialVisuals<Slider>(section).ToList();check(sliders.Count==6,"zoom, positioning, opacity, dimming and blur controls are present");sliders[0].Value=1.4;sliders[1].Value=.2;sliders[2].Value=.7;sliders[3].Value=.8;sliders[4].Value=.25;sliders[5].Value=3;check(main.backgroundOptions.Zoom==1.4&&main.backgroundOptions.Horizontal==.2&&main.backgroundOptions.Vertical==.7&&main.backgroundOptions.Opacity==.8&&main.backgroundOptions.Dimming==.25&&main.backgroundOptions.Blur==3,"sliders update background properties immediately");main.UpdateLayout();Program.CaptureVisual(main,Path.Combine(root,"background-covers.png"));
   main.SetView("List");main.UpdateLayout();check(ReferenceEquals(main.table.Background,Brushes.Transparent),"List allows the custom background to show through");Program.CaptureVisual(main,Path.Combine(root,"background-list.png"));main.Width=900;main.Height=650;main.UpdateLayout();check(main.backgroundSurface.ActualWidth>800&&main.backgroundSurface.ActualHeight>500,"background follows window resize");
   OptionsStore.Save(main.CurrentSettings());string name=main.backgroundOptions.File;options.Close();main.Close();var reopened=new MainWindow(library);reopened.Show();var timeout=DateTime.UtcNow.AddSeconds(10);while(reopened.BackgroundImage==null&&DateTime.UtcNow<timeout)ReviewTests.Pump(20);check(reopened.BackgroundImage!=null&&reopened.backgroundOptions.Zoom==1.4&&reopened.backgroundOptions.File==name&&reopened.backgroundOptions.Blur==3,"background and adjustments persist after reopening");
   var resetOptions=new AboutWindow{Owner=reopened};resetOptions.Show();check(!TrialVisuals<Button>(resetOptions).Any(b=>Convert.ToString(b.Content)=="Reset framing")&&reopened.backgroundOptions.Zoom==1.4&&reopened.backgroundOptions.Horizontal==.2&&reopened.backgroundOptions.Vertical==.7&&reopened.backgroundOptions.Blur==3,"opening settings preserves framing without a reset button");
   string bad=Path.Combine(root,"bad.png");File.WriteAllText(bad,"invalid image");bool rejected=false;try{WaitBackground(reopened.ImportBackground(bad));}catch{rejected=true;}check(rejected&&reopened.BackgroundImage!=null&&reopened.backgroundOptions.File==name,"failed import preserves the current background");
   TrialVisuals<Button>(resetOptions).First(b=>Convert.ToString(b.Content)=="Remove background").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(reopened.BackgroundImage==null&&reopened.backgroundOptions.File==null&&ReferenceEquals(reopened.table.Background,UI.Brush("ListBackground")),"removal restores the normal background in List");check(OptionsStore.Load().CustomBackground.File==null&&!File.Exists(managed),"removal persists and deletes only the managed image");resetOptions.Close();reopened.Close();
   OptionsStore.Save(new ViewSettings{CustomBackground=new BackgroundSettings{File=name}});var missing=new MainWindow(new Library());missing.Show();ReviewTests.Pump(300);check(missing.BackgroundImage==null,"missing images leave a usable normal background");missing.Close();
   File.WriteAllText(Path.Combine(root,"custom-background-results.txt"),"PASS: "+count+" custom background, framing, controls, persistence and cleanup checks");return 0;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"custom-background-results.txt"),ex.ToString());return 1;}
 }
 BackgroundSettings backgroundOptions=new BackgroundSettings();BitmapSource backgroundImage;BackgroundSurface backgroundSurface;bool backgroundClosed;int backgroundGeneration;
 internal event Action BackgroundChanged;
 internal BackgroundSettings BackgroundOptions{get{return backgroundOptions.Copy();}}
 internal BitmapSource BackgroundImage{get{return backgroundImage;}}
 void InitializeBackground(DockPanel content,ViewSettings settings){
  backgroundOptions=(settings.CustomBackground??new BackgroundSettings()).Validated();backgroundSurface=new BackgroundSurface();var canvas=new Grid();canvas.Children.Add(backgroundSurface);canvas.Children.Add(content);Content=canvas;UpdateBackground();
  Loaded+=async(s,e)=>{if(backgroundOptions.File==null)return;int generation=backgroundGeneration;string root=Store.Root,name=backgroundOptions.File;try{var image=await Task.Run(()=>BackgroundFiles.Load(root,name));if(!backgroundClosed&&generation==backgroundGeneration){backgroundImage=image;UpdateBackground();}}catch{if(!backgroundClosed&&generation==backgroundGeneration){backgroundImage=null;UpdateBackground();}}};
  Closed+=(s,e)=>{backgroundClosed=true;backgroundGeneration++;backgroundImage=null;backgroundSurface.Update(null,new BackgroundSettings());BackgroundChanged=null;};
 }
 void UpdateBackground(){if(backgroundSurface==null)return;backgroundSurface.Update(backgroundImage,backgroundOptions);if(table!=null)table.Background=backgroundImage==null?UI.Brush("ListBackground"):Brushes.Transparent;var changed=BackgroundChanged;if(changed!=null)changed();}
 internal void AdjustBackground(BackgroundSettings settings){backgroundOptions=settings.Validated();UpdateBackground();ScheduleSettings();}
 internal async Task ImportBackground(string file){
  int generation=++backgroundGeneration;string root=Store.Root;var asset=await Task.Run(()=>BackgroundFiles.Import(root,file));
  if(backgroundClosed||generation!=backgroundGeneration){BackgroundFiles.Delete(root,asset.File);return;}
  var previous=backgroundOptions;var next=previous.Copy();next.File=asset.File;next.Zoom=1;next.Horizontal=next.Vertical=.5;backgroundOptions=next;
  try{if(!preview)OptionsStore.Save(CurrentSettings());}catch{backgroundOptions=previous;BackgroundFiles.Delete(root,asset.File);throw;}
  backgroundImage=asset.Image;UpdateBackground();BackgroundFiles.Delete(root,previous.File);
 }
 internal void RemoveBackground(){var previous=backgroundOptions;backgroundOptions=previous.Copy();backgroundOptions.File=null;try{if(!preview)OptionsStore.Save(CurrentSettings());}catch{backgroundOptions=previous;throw;}backgroundGeneration++;backgroundImage=null;UpdateBackground();BackgroundFiles.Delete(Store.Root,previous.File);}
}
public static class BackgroundContent {
 public static void Build(Panel root,Window owner){
  var preview=new BackgroundSurface{Height=188,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};var previewFrame=new Border{Height=190,Background=UI.Brush("#10131C"),BorderBrush=UI.Line,BorderThickness=new Thickness(1),Child=preview,Margin=new Thickness(0,0,0,12)};root.Children.Add(previewFrame);
  var status=UI.Label("",12,UI.Muted);status.Visibility=Visibility.Collapsed;status.TextWrapping=TextWrapping.Wrap;root.Children.Add(status);
  var buttons=new WrapPanel{Margin=new Thickness(0,12,0,12)};root.Children.Add(buttons);var controls=new StackPanel();bool syncing=false,closed=false;MainWindow main=null;
  var load=UI.Button("Load image…",()=>{});buttons.Children.Add(load);var remove=UI.Button("Remove background",()=>{try{if(main!=null)main.RemoveBackground();}catch(Exception ex){UI.Error(owner,ex.Message);}});buttons.Children.Add(remove);
  root.Children.Add(controls);
  var sliders=new System.Collections.Generic.List<Slider>();var labels=new System.Collections.Generic.List<TextBlock>();
  string[] names={"Background zoom","Horizontal position","Vertical position","Background opacity","Background dimming","Background blur"};double[] min={1,0,0,0,0,0},max={3,1,1,1,.9,30};
  Func<BackgroundSettings,double[]> values=s=>new[]{s.Zoom,s.Horizontal,s.Vertical,s.Opacity,s.Dimming,s.Blur};
  Action update=()=>{if(main==null||closed)return;syncing=true;double aspect=Math.Max(1,main.ActualWidth)/Math.Max(1,main.ActualHeight-34);preview.Width=Math.Max(1,Math.Min(Math.Max(1,previewFrame.ActualWidth-2),188*aspect));preview.Height=preview.Width/aspect;var settings=main.BackgroundOptions;preview.Update(main.BackgroundImage,settings);double[] current=values(settings);for(int i=0;i<sliders.Count;i++){sliders[i].Value=current[i];labels[i].Text=names[i]+" · "+Math.Round(current[i]*(i==5?1:100))+(i==5?" px":"%");}bool active=main.BackgroundImage!=null;controls.IsEnabled=active;remove.IsEnabled=settings.File!=null;status.Text=!active&&settings.File!=null?"Background unavailable. Load another image or remove it.":"";status.Visibility=string.IsNullOrEmpty(status.Text)?Visibility.Collapsed:Visibility.Visible;syncing=false;};
  for(int index=0;index<names.Length;index++){int i=index;var label=UI.Label(names[i],12,UI.Text);controls.Children.Add(label);labels.Add(label);var slider=new Slider{Minimum=min[i],Maximum=max[i],TickFrequency=i==5?1:.01,IsSnapToTickEnabled=true,Margin=new Thickness(4,8,4,14)};System.Windows.Automation.AutomationProperties.SetName(slider,names[i]);controls.Children.Add(slider);sliders.Add(slider);slider.ValueChanged+=(s,e)=>{if(syncing||main==null)return;var settings=main.BackgroundOptions;switch(i){case 0:settings.Zoom=slider.Value;break;case 1:settings.Horizontal=slider.Value;break;case 2:settings.Vertical=slider.Value;break;case 3:settings.Opacity=slider.Value;break;case 4:settings.Dimming=slider.Value;break;case 5:settings.Blur=slider.Value;break;}main.AdjustBackground(settings);};}
  load.Click+=async(s,e)=>{if(main==null)return;var dialog=new OpenFileDialog{Title="Choose a background",Filter="Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.webp",CheckFileExists=true};if(dialog.ShowDialog(owner)!=true)return;load.IsEnabled=false;remove.IsEnabled=false;controls.IsEnabled=false;status.Text="Preparing background…";status.Visibility=Visibility.Visible;try{await main.ImportBackground(dialog.FileName);}catch(Exception ex){if(!closed)UI.Error(owner,"Could not load the background.\n\n"+ex.Message);}finally{if(!closed){load.IsEnabled=true;update();}}};
  previewFrame.SizeChanged+=(s,e)=>update();
  owner.Loaded+=(s,e)=>{main=owner.Owner as MainWindow;if(main!=null)main.BackgroundChanged+=update;update();};owner.Closed+=(s,e)=>{closed=true;if(main!=null)main.BackgroundChanged-=update;preview.Update(null,new BackgroundSettings());};
 }
}
}
