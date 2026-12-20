using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BacklauncherApp {
public static class CoverFraming {
 public const double ListWidth=64,ListHeight=94;
 public const double CardWidth=216,CardHeight=300;
 // Weak references reuse decoded pixels while a view still owns them, without
 // retaining an additional library of images in memory or on disk.
 sealed class CachedImage {
  public long Length,Modified;public WeakReference Image;
 }
 static readonly Dictionary<string,CachedImage> images=new Dictionary<string,CachedImage>(StringComparer.OrdinalIgnoreCase);
 static readonly LinkedList<string> imageOrder=new LinkedList<string>();
 static int lookupsSincePrune;
 const int CacheLimit=128;
 internal static int CachedImageCount{get{lock(images)return images.Count;}}
 public static double Clamp(double value,double min,double max,double fallback){return double.IsNaN(value)||double.IsInfinity(value)?fallback:Math.Max(min,Math.Min(max,value));}
 public static BitmapSource Load(string path,int maximum){
  path=Store.ResolveCover(path);if(string.IsNullOrWhiteSpace(path))return null;
  var info=new FileInfo(Path.GetFullPath(path));if(!info.Exists)return null;
  string key=info.FullName+"|"+maximum;long length=info.Length,modified=info.LastWriteTimeUtc.Ticks;
  lock(images){
   if(++lookupsSincePrune>=16)PruneImages();
   CachedImage cached;
   if(images.TryGetValue(key,out cached)){
    var image=cached.Image.Target as BitmapSource;
    if(image!=null&&cached.Length==length&&cached.Modified==modified)return image;
    if(image==null){images.Remove(key);imageOrder.Remove(key);}
   }
  }
  BitmapImage bitmap;
  using(var file=File.OpenRead(info.FullName)){
   var decoder=BitmapDecoder.Create(file,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);var header=decoder.Frames[0];
   double scale=Math.Min(1,(double)maximum/Math.Max(header.PixelWidth,header.PixelHeight));
   int width=Math.Max(1,(int)(header.PixelWidth*scale)),height=Math.Max(1,(int)(header.PixelHeight*scale));
   file.Position=0;bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=file;
   if(header.PixelWidth>=header.PixelHeight)bitmap.DecodePixelWidth=width;else bitmap.DecodePixelHeight=height;
   bitmap.EndInit();bitmap.Freeze();
  }
  lock(images){
   if(!images.ContainsKey(key)){
    if(images.Count>=CacheLimit)PruneImages();
    if(images.Count>=CacheLimit){images.Remove(imageOrder.First.Value);imageOrder.RemoveFirst();}
    imageOrder.AddLast(key);
   }
   images[key]=new CachedImage{Length=length,Modified=modified,Image=new WeakReference(bitmap)};
  }
  return bitmap;
 }
 // Caller holds the cache lock.
 static void PruneImages(){
  lookupsSincePrune=0;
  for(var node=imageOrder.First;node!=null;){
   var next=node.Next;
   if(!images[node.Value].Image.IsAlive){images.Remove(node.Value);imageOrder.Remove(node);}
   node=next;
  }
 }
 public static Int32Rect Region(BitmapSource image,double width,double height,double zoom,double x,double y){double ratio=width/height;zoom=Clamp(zoom,1,4,1);double cropWidth=Math.Min(image.PixelWidth,image.PixelHeight*ratio)/zoom;int w=Math.Max(1,Math.Min(image.PixelWidth,(int)Math.Round(cropWidth))),h=Math.Max(1,Math.Min(image.PixelHeight,(int)Math.Round(cropWidth/ratio)));int left=(int)Math.Round((image.PixelWidth-w)*Clamp(x,0,1,.5)),top=(int)Math.Round((image.PixelHeight-h)*Clamp(y,0,1,.5));return new Int32Rect(left,top,w,h);}
 public static BitmapSource Crop(BitmapSource image,double width,double height,double zoom,double x,double y){if(image==null)return null;var result=new CroppedBitmap(image,Region(image,width,height,zoom,x,y));result.Freeze();return result;}
 internal static int DecodeSize(double width,double height,double zoom){double pixels=Math.Max(width,height)*Clamp(zoom,1,4,1)*1.5;return (int)Clamp(Math.Ceiling(pixels/128)*128,256,2048,520);}
 public static BitmapSource Image(Entry entry,double width,double height,int maximum=520){return Crop(Load(entry.Cover,maximum),width,height,entry.CoverZoom,entry.CoverX,entry.CoverY);}
}
public class ListCoverPresenter:Border {
 public ListCoverPresenter(){DataContextChanged+=(s,e)=>{var row=DataContext as EntryRow;Child=row==null||string.IsNullOrWhiteSpace(row.Item.Cover)?null:new DeferredCoverImage(row.Item,CoverFraming.ListWidth,CoverFraming.ListHeight,()=>{}){Stretch=Stretch.UniformToFill};};}
}
public class DeferredCoverImage : Image {
 internal static readonly SemaphoreSlim loaders=new SemaphoreSlim(2);
 readonly Entry entry;readonly double width,height;readonly Action missing;
 CancellationTokenSource pending;
 System.Windows.Threading.DispatcherOperation queued;
 ScrollViewer viewport;int decodedMaximum,failedMaximum;
 public DeferredCoverImage(Entry item,double coverWidth,double coverHeight,Action onMissing){
  entry=new Entry{Cover=item.Cover,CoverZoom=item.CoverZoom,CoverX=item.CoverX,CoverY=item.CoverY};width=coverWidth;height=coverHeight;missing=onMissing;UseLayoutRounding=true;SnapsToDevicePixels=true;RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
  Loaded+=(s,e)=>{DependencyObject parent=VisualTreeHelper.GetParent(this);while(parent!=null&&!(parent is ScrollViewer))parent=VisualTreeHelper.GetParent(parent);viewport=parent as ScrollViewer;if(viewport!=null)viewport.ScrollChanged+=ViewportChanged;UpdateViewport();};
  SizeChanged+=(s,e)=>{if(IsLoaded)UpdateViewport();};
  Unloaded+=(s,e)=>{if(viewport!=null)viewport.ScrollChanged-=ViewportChanged;viewport=null;ReleaseCover();};
 }
 void ViewportChanged(object sender,ScrollChangedEventArgs e){if(e.VerticalChange!=0||e.HorizontalChange!=0||e.ViewportHeightChange!=0||e.ViewportWidthChange!=0||e.ExtentHeightChange!=0)UpdateViewport();}
 bool InViewport(){if(!IsLoaded)return false;if(viewport==null)return true;var slot=VisualTreeHelper.GetParent(this) as FrameworkElement;if(slot==null||slot.ActualWidth<=0||slot.ActualHeight<=0||viewport.ActualHeight<=0)return false;try{return slot.TransformToAncestor(viewport).TransformBounds(new Rect(slot.RenderSize)).IntersectsWith(new Rect(0,-CoverFraming.CardHeight,viewport.ActualWidth,viewport.ActualHeight+2*CoverFraming.CardHeight));}catch(InvalidOperationException){return false;}}
 void ReleaseCover(){decodedMaximum=failedMaximum=0;if(queued!=null){queued.Abort();queued=null;}if(pending!=null){pending.Cancel();pending=null;}Source=null;}
 int DesiredDecodeSize(){double w=ActualWidth,h=ActualHeight;var window=Window.GetWindow(this);if(window!=null&&w>0&&h>0){try{var bounds=TransformToAncestor(window).TransformBounds(new Rect(0,0,w,h));w=bounds.Width;h=bounds.Height;}catch(InvalidOperationException){}}var source=PresentationSource.FromVisual(this);if(source!=null&&source.CompositionTarget!=null){w*=source.CompositionTarget.TransformToDevice.M11;h*=source.CompositionTarget.TransformToDevice.M22;}return CoverFraming.DecodeSize(w>0?w:width,h>0?h:height,entry.CoverZoom);}
 void UpdateViewport(){if(!InViewport()){ReleaseCover();return;}if((Math.Max(decodedMaximum,failedMaximum)<DesiredDecodeSize())&&pending==null&&queued==null)queued=Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(()=>{queued=null;if(InViewport())LoadCover();}));}
 async void LoadCover(){
  if(pending!=null||Math.Max(decodedMaximum,failedMaximum)>=DesiredDecodeSize())return;
  var lifetime=new CancellationTokenSource();pending=lifetime;bool entered=false;int maximum=0;
  try{
   await loaders.WaitAsync(lifetime.Token);entered=true;
   if(!InViewport())return;
   maximum=DesiredDecodeSize();var bitmap=await Task.Run(()=>CoverFraming.Image(entry,width,height,maximum),lifetime.Token);
   if(lifetime.IsCancellationRequested||!InViewport())return;
   if(bitmap==null){failedMaximum=maximum;if(Source==null)missing();}else{decodedMaximum=maximum;failedMaximum=0;Source=bitmap;}
  }catch(OperationCanceledException){}catch{if(!lifetime.IsCancellationRequested&&IsLoaded){failedMaximum=maximum;if(Source==null)missing();}}
  finally{if(entered)loaders.Release();if(ReferenceEquals(pending,lifetime))pending=null;lifetime.Dispose();if(Source!=null&&Math.Max(decodedMaximum,failedMaximum)<DesiredDecodeSize())UpdateViewport();}
 }
}
public static class CoverFramingTests {
 public static int Run(string root){Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;int passed=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);passed++;};try{
  var pixels=new byte[300*200*4];for(int row=0;row<200;row++)for(int col=0;col<300;col++){int i=(row*300+col)*4;pixels[i+(col<100?2:col<200?1:0)]=255;pixels[i+3]=255;}
  var source=BitmapSource.Create(300,200,96,96,PixelFormats.Bgra32,null,pixels,1200);string path=Path.Combine(root,"test-cover.png");var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(source));using(var file=File.Create(path))png.Save(file);byte[] original=File.ReadAllBytes(path);
  for(int focus=0;focus<3;focus++){var crop=CoverFraming.Crop(source,100,200,1,focus/2.0,.5);var color=new byte[4];crop.CopyPixels(new Int32Rect(crop.PixelWidth/2,crop.PixelHeight/2,1,1),color,4,0);check(color[2-focus]==255,"focus selects correct band "+focus);}
  check(CoverFraming.Region(source,100,200,2,.5,.5).Width==50,"zoom halves visible width");check(CoverFraming.Region(source,100,200,double.NaN,9,-9).X==200,"invalid values bounded");check(CoverFraming.Load(path,90).PixelWidth==90,"preview decoding capped");
  check(CoverFraming.DecodeSize(64,94,1)<CoverFraming.DecodeSize(216,300,1)&&CoverFraming.DecodeSize(216,300,4)>520,"decoding follows view size and retains pixels for zoomed covers");check(CoverFraming.DecodeSize(10000,10000,4)==2048,"image decode budget is bounded");
  var detail=new DrawingVisual();using(var dc=detail.RenderOpen()){dc.DrawRectangle(Brushes.MidnightBlue,null,new Rect(0,0,600,900));for(int i=0;i<600;i+=4)dc.DrawLine(new Pen(i%8==0?Brushes.White:Brushes.LightSkyBlue,1),new Point(i,0),new Point(600-i,900));dc.DrawEllipse(Brushes.Gold,null,new Point(300,300),150,150);dc.DrawText(new FormattedText("DETAIL",System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),90,Brushes.White,1.0),new Point(100,650));}var detailBitmap=new RenderTargetBitmap(600,900,96,96,PixelFormats.Pbgra32);detailBitmap.Render(detail);var detailEncoder=new PngBitmapEncoder();detailEncoder.Frames.Add(BitmapFrame.Create(detailBitmap));string detailPath=Path.Combine(root,"detail-cover.png");using(var file=File.Create(detailPath))detailEncoder.Save(file);
  var qualityImage=new DeferredCoverImage(new Entry{Cover=detailPath},64,94,()=>{});check(RenderOptions.GetBitmapScalingMode(qualityImage)==BitmapScalingMode.HighQuality&&qualityImage.SnapsToDevicePixels&&qualityImage.UseLayoutRounding,"thumbnails use high quality reduction and pixel alignment");
  var qualityHost=new Window{Content=qualityImage,Width=100,Height=150};qualityHost.Show();qualityHost.UpdateLayout();ReviewTests.Pump(250);check(qualityImage.Source!=null&&qualityImage.Source.IsFrozen,"high quality thumbnail retains asynchronous frozen decoding");Program.CaptureVisual(qualityHost,Path.Combine(root,"small-cover-quality.png"));int thumbnailPixels=((BitmapSource)qualityImage.Source).PixelHeight;qualityHost.Width=350;qualityHost.Height=500;qualityHost.UpdateLayout();ReviewTests.Pump(500);qualityHost.UpdateLayout();ReviewTests.Pump(200);check(qualityImage.Source!=null&&((BitmapSource)qualityImage.Source).PixelHeight>thumbnailPixels,"enlarging an image reloads enough pixels: before="+thumbnailPixels+", after="+(qualityImage.Source==null?0:((BitmapSource)qualityImage.Source).PixelHeight)+", control="+qualityImage.ActualWidth+"x"+qualityImage.ActualHeight);Program.CaptureVisual(qualityHost,Path.Combine(root,"large-cover-quality.png"));var lastImage=qualityImage.Source;File.Delete(detailPath);qualityHost.Width=500;qualityHost.Height=700;qualityHost.UpdateLayout();ReviewTests.Pump(300);check(ReferenceEquals(lastImage,qualityImage.Source),"failed higher resolution load keeps the displayed image");qualityHost.Close();
  var playlistEntry=new Entry{Cover=path,CoverZoom=2,CoverX=.2,CoverY=.8,PlaylistFiles=new List<string>(new string[100000])};var snapshotImage=new DeferredCoverImage(playlistEntry,64,94,()=>{});var snapshot=(Entry)typeof(DeferredCoverImage).GetField("entry",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(snapshotImage);check(snapshot.PlaylistFiles==null||snapshot.PlaylistFiles.Count==0,"cover snapshot does not copy playlist paths");playlistEntry.CoverZoom=3;check(snapshot.Cover==path&&snapshot.CoverZoom==2&&snapshot.CoverX==.2&&snapshot.CoverY==.8,"cover snapshot keeps independent framing");
  int misses=0;var absent=new DeferredCoverImage(new Entry{Cover=Path.Combine(root,"missing.png")},64,94,()=>misses++){Width=64,Height=94};var absentHost=new Window{Content=absent,Width=200,Height=200};absentHost.Show();absentHost.UpdateLayout();ReviewTests.Pump(250);for(int i=0;i<5;i++){absent.Width=65+i;absentHost.UpdateLayout();typeof(DeferredCoverImage).GetMethod("UpdateViewport",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(absent,null);ReviewTests.Pump(100);}check(misses==1,"missing cover attempts stay bounded within the same decode size; attempts="+misses);absentHost.Close();
  var serializer=new System.Xml.Serialization.XmlSerializer(typeof(Entry));Entry old;using(var reader=new StringReader("<Entry><Title>Old library</Title></Entry>"))old=(Entry)serializer.Deserialize(reader);check(old.CoverZoom==1&&old.CoverX==.5&&old.CoverY==.5,"older entries default to centered framing");
  var entry=new Entry{Title="Framed",Cover=Store.ImportCover(path),CoverZoom=2.3,CoverX=.2,CoverY=.8};var library=new Library();library.Entries.Add(entry);Store.Save(library);var loaded=Store.Load().Entries[0];check(loaded.CoverZoom==2.3&&loaded.CoverX==.2&&loaded.CoverY==.8,"framing persists");check(new EntryRow(loaded,()=>{},()=>{}).Cover!=null,"list renders framed image");
  int count=Directory.GetFiles(Store.CoversRoot).Length;var editor=new Editor(loaded);editor.Show();editor.Close();check(loaded.CoverZoom==2.3&&loaded.CoverX==.2,"cancel editor preserves entry");var dialog=new CoverFramingWindow(entry.Cover,2.3,.2,.8);dialog.Show();dialog.UpdateLayout();check(dialog.SelectedZoom==2.3&&dialog.SelectedX==.2&&dialog.SelectedY==.8,"dialog restores framing");dialog.Close();check(Directory.GetFiles(Store.CoversRoot).Length==count&&Convert.ToBase64String(original)==Convert.ToBase64String(File.ReadAllBytes(path)),"framing creates no images and preserves original");
  var canceled=new Editor(loaded);canceled.Show();canceled.SetCoverFraming(4,1,0);canceled.Close();check(loaded.CoverZoom==2.3&&loaded.CoverX==.2,"cancel discards changed framing");var saved=new Editor(loaded);saved.Loaded+=(s,e)=>{saved.SetCoverFraming(1.5,.1,.9);saved.Save();};check(saved.ShowDialog()==true&&saved.Result.CoverZoom==1.5&&saved.Result.CoverX==.1&&saved.Result.CoverY==.9,"editor saves adjusted framing");check(loaded.CoverZoom==2.3,"editor keeps original until save committed");
  string archive=Path.Combine(root,"framed.zip");LibraryArchive.Export(archive,library);var imported=LibraryArchive.Import(archive,new Library(),true).Entries[0];check(imported.CoverZoom==2.3&&imported.CoverX==.2&&imported.CoverY==.8,"export import preserves framing");
  File.WriteAllText(Path.Combine(root,"framing-results.txt"),"PASS: "+passed+" checks");return 0;
 }catch(Exception ex){File.WriteAllText(Path.Combine(root,"framing-results.txt"),ex.ToString());return 1;}}
}
public class CoverFramingWindow:Window {
 const double FrameWidth=CoverFraming.CardWidth*1.5,FrameHeight=CoverFraming.CardHeight*1.5;
 readonly BitmapSource source;readonly Image preview,listPreview;readonly Border dragArea;readonly Slider zoom;double x,y,startX,startY;Point dragStart;bool dragging;
 public double SelectedZoom{get{return zoom.Value;}}public double SelectedX{get{return x;}}public double SelectedY{get{return y;}}
 public CoverFramingWindow(string path,double initialZoom,double initialX,double initialY){source=CoverFraming.Load(path,900);if(source==null)throw new IOException("Choose a valid cover image first.");x=CoverFraming.Clamp(initialX,0,1,.5);y=CoverFraming.Clamp(initialY,0,1,.5);UI.ConfigureWindow(this);Title="Adjust cover";Width=650;Height=640;MinWidth=600;MinHeight=500;WindowStartupLocation=WindowStartupLocation.CenterOwner;var root=new DockPanel{Margin=new Thickness(24)};Content=root;var top=new StackPanel();top.Children.Add(UI.Serif("Adjust cover",26));var help=UI.Label("Drag the cover to frame it. Use the slider or mouse wheel to zoom. Your original image is kept.",13,UI.Muted);help.Margin=new Thickness(0,8,0,18);top.Children.Add(help);DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);var bottom=new StackPanel{Margin=new Thickness(0,16,0,0)};bottom.Children.Add(UI.Label("Zoom",12,UI.Muted));zoom=new Slider{Minimum=1,Maximum=4,Value=CoverFraming.Clamp(initialZoom,1,4,1),TickFrequency=.05,IsSnapToTickEnabled=true,Margin=new Thickness(0,8,0,16)};System.Windows.Automation.AutomationProperties.SetName(zoom,"Cover zoom");bottom.Children.Add(zoom);var buttons=new DockPanel{LastChildFill=false};var use=UI.Button("Use framing",()=>{DialogResult=true;},true);DockPanel.SetDock(use,Dock.Right);buttons.Children.Add(use);var cancel=UI.Button("Cancel",()=>{DialogResult=false;});DockPanel.SetDock(cancel,Dock.Right);buttons.Children.Add(cancel);buttons.Children.Add(UI.Button("Center",()=>{x=y=.5;Render();}));buttons.Children.Add(UI.Button("Reset",()=>{x=y=.5;zoom.Value=1;Render();}));bottom.Children.Add(buttons);DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);var middle=new Grid();middle.ColumnDefinitions.Add(new ColumnDefinition());middle.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(135)});var coverBox=new Viewbox{Stretch=Stretch.Uniform};dragArea=new Border{Width=FrameWidth,Height=FrameHeight,ClipToBounds=true,Background=UI.Paper,Cursor=Cursors.SizeAll};preview=new Image{Stretch=Stretch.Fill};dragArea.Child=preview;coverBox.Child=dragArea;middle.Children.Add(coverBox);var side=new StackPanel{Margin=new Thickness(18,0,0,0)};side.Children.Add(UI.Label("LIST PREVIEW",11,UI.Muted));listPreview=new Image{Width=78,Height=114,Stretch=Stretch.Fill,Margin=new Thickness(0,12,0,0),HorizontalAlignment=HorizontalAlignment.Left};side.Children.Add(listPreview);Grid.SetColumn(side,1);middle.Children.Add(side);root.Children.Add(middle);zoom.ValueChanged+=(s,e)=>{dragging=false;dragArea.ReleaseMouseCapture();Render();};dragArea.MouseLeftButtonDown+=(s,e)=>{dragging=true;dragStart=e.GetPosition(dragArea);startX=x;startY=y;dragArea.CaptureMouse();e.Handled=true;};dragArea.MouseMove+=(s,e)=>{if(!dragging)return;var point=e.GetPosition(dragArea);var crop=CoverFraming.Region(source,FrameWidth,FrameHeight,zoom.Value,startX,startY);if(source.PixelWidth>crop.Width)x=CoverFraming.Clamp(startX-(point.X-dragStart.X)*crop.Width/FrameWidth/(source.PixelWidth-crop.Width),0,1,.5);if(source.PixelHeight>crop.Height)y=CoverFraming.Clamp(startY-(point.Y-dragStart.Y)*crop.Height/FrameHeight/(source.PixelHeight-crop.Height),0,1,.5);Render();};dragArea.MouseLeftButtonUp+=(s,e)=>{dragging=false;dragArea.ReleaseMouseCapture();};dragArea.LostMouseCapture+=(s,e)=>dragging=false;dragArea.MouseWheel+=(s,e)=>{zoom.Value=CoverFraming.Clamp(zoom.Value+(e.Delta>0?.1:-.1),1,4,1);e.Handled=true;};KeyDown+=(s,e)=>{if(e.Key==Key.Escape)DialogResult=false;};Render();}
 void Render(){RenderOptions.SetBitmapScalingMode(preview,BitmapScalingMode.HighQuality);RenderOptions.SetBitmapScalingMode(listPreview,BitmapScalingMode.HighQuality);preview.Source=CoverFraming.Crop(source,FrameWidth,FrameHeight,zoom.Value,x,y);listPreview.Source=CoverFraming.Crop(source,CoverFraming.ListWidth,CoverFraming.ListHeight,zoom.Value,x,y);}
}
}
