using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace BacklauncherApp {
public static class WindowBounds {
 // All coordinates here are native pixels, including on secondary/high-DPI monitors.
 internal static Rect ClampDialog(Rect bounds,Rect work){int width=Math.Min(bounds.Width,work.Width),height=Math.Min(bounds.Height,work.Height);int left=Math.Max(work.Left,Math.Min(bounds.Left,work.Right-width)),top=Math.Max(work.Top,Math.Min(bounds.Top,work.Bottom-height));return new Rect{Left=left,Top=top,Right=left+width,Bottom=top+height};}
 public static void KeepDialogVisible(Window window){
  if(window.WindowState!=WindowState.Normal)return;
  IntPtr handle=new WindowInteropHelper(window).Handle;MonitorInfo monitor;
  IntPtr owner=window.Owner==null?handle:new WindowInteropHelper(window.Owner).Handle;
  if(handle==IntPtr.Zero||!Monitor(owner,out monitor))return;
  var source=PresentationSource.FromVisual(window);if(source==null||source.CompositionTarget==null)return;
  var scale=source.CompositionTarget.TransformFromDevice;
  var work=monitor.Work;work.Left+=8;work.Top+=8;work.Right-=8;work.Bottom-=8;
  double maxWidth=work.Width*scale.M11,maxHeight=work.Height*scale.M22;
  window.MinWidth=Math.Min(window.MinWidth,maxWidth);window.MinHeight=Math.Min(window.MinHeight,maxHeight);
  window.MaxWidth=maxWidth;window.MaxHeight=maxHeight;
  window.Width=Math.Min(window.Width,maxWidth);window.Height=Math.Min(window.Height,maxHeight);
  window.UpdateLayout();Rect current;if(!GetWindowRect(handle,out current))return;
  var fitted=ClampDialog(current,work);
  SetWindowPos(handle,IntPtr.Zero,fitted.Left,fitted.Top,fitted.Width,fitted.Height,0x0004|0x0010);
 }
 [StructLayout(LayoutKind.Sequential)]public struct Point{public int X,Y;}
 [StructLayout(LayoutKind.Sequential)]public struct Rect{public int Left,Top,Right,Bottom;public int Width{get{return Right-Left;}}public int Height{get{return Bottom-Top;}}}
 [StructLayout(LayoutKind.Sequential)]struct MonitorInfo{public int Size;public Rect Monitor,Work;public int Flags;}
 [StructLayout(LayoutKind.Sequential)]struct MinMaxInfo{public Point Reserved,MaxSize,MaxPosition,MinTrackSize,MaxTrackSize;}
 [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr window,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Auto)]static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr window,out Rect rectangle);
 static bool Monitor(IntPtr window,out MonitorInfo info){info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};IntPtr monitor=MonitorFromWindow(window,2);return monitor!=IntPtr.Zero&&GetMonitorInfo(monitor,ref info);}
 public static void Attach(Window window){IntPtr handle=new WindowInteropHelper(window).Handle;if(handle==IntPtr.Zero)return;var source=HwndSource.FromHwnd(handle);if(source==null)return;source.AddHook((IntPtr hwnd,int message,IntPtr wparam,IntPtr lparam,ref bool handled)=>{if(message==0x0024){MonitorInfo info;if(lparam!=IntPtr.Zero&&Monitor(hwnd,out info)){var bounds=(MinMaxInfo)Marshal.PtrToStructure(lparam,typeof(MinMaxInfo));bounds.MaxPosition=new Point{X=info.Work.Left-info.Monitor.Left,Y=info.Work.Top-info.Monitor.Top};bounds.MaxSize=new Point{X=info.Work.Width,Y=info.Work.Height};Marshal.StructureToPtr(bounds,lparam,false);handled=true;}}else if(message==0x02E0||message==0x007E||message==0x001A){window.Dispatcher.BeginInvoke(new Action(()=>UpdateMaximized(window)));}return IntPtr.Zero;});window.Loaded+=(s,e)=>UpdateMaximized(window);window.StateChanged+=(s,e)=>UpdateMaximized(window);}
 static void UpdateMaximized(Window window){if(window.WindowState!=WindowState.Maximized)return;IntPtr handle=new WindowInteropHelper(window).Handle;MonitorInfo info;if(handle!=IntPtr.Zero&&Monitor(handle,out info))SetWindowPos(handle,IntPtr.Zero,info.Work.Left,info.Work.Top,info.Work.Width,info.Work.Height,0x0004|0x0010|0x0020);}
 public static double AvailableHeight(Window window){var visual=window.Owner??window;IntPtr handle=new WindowInteropHelper(visual).Handle;MonitorInfo info;if(handle!=IntPtr.Zero&&Monitor(handle,out info)){var source=PresentationSource.FromVisual(visual);double scale=source==null||source.CompositionTarget==null?1:source.CompositionTarget.TransformFromDevice.M22;return info.Work.Height*scale;}return SystemParameters.WorkArea.Height;}
 static void TestDialogs(Window owner,Action<bool,string> check){
  foreach(var work in new[]{new Rect{Left=0,Top=0,Right=1366,Bottom=728},new Rect{Left=-1920,Top=-200,Right=0,Bottom=840},new Rect{Left=0,Top=40,Right=1920,Bottom=1080}}){
   var fitted=ClampDialog(new Rect{Left=work.Left-100,Top=work.Top-300,Right=work.Left+2100,Bottom=work.Top+1400},work);
   check(fitted.Left>=work.Left&&fitted.Top>=work.Top&&fitted.Right<=work.Right&&fitted.Bottom<=work.Bottom,"oversized dialog contained with monitor offsets");
  }
  foreach(Window dialog in new Window[]{new Editor(null),new CoverPicker("Book","",false)}){
   dialog.Owner=owner;dialog.Show();ReviewTests.Pump(100);
   MonitorInfo monitor;Rect native;Monitor(new WindowInteropHelper(owner).Handle,out monitor);
   GetWindowRect(new WindowInteropHelper(dialog).Handle,out native);
   check(native.Left>=monitor.Work.Left&&native.Top>=monitor.Work.Top&&native.Right<=monitor.Work.Right&&native.Bottom<=monitor.Work.Bottom,"dialog initially contained: "+dialog.Title);
   dialog.Top=-10000;KeepDialogVisible(dialog);GetWindowRect(new WindowInteropHelper(dialog).Handle,out native);
   check(native.Top>=monitor.Work.Top&&native.Bottom<=monitor.Work.Bottom,"offscreen dialog repositioned: "+dialog.Title);
   dialog.Close();
  }
 }
 public static int Test(string root){Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;try{int count=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};var library=new Library();library.Entries.Add(new Entry{Title="Maximized layout",Media="Game"});var window=new MainWindow(library,true){Width=900,Height=650};window.Show();window.UpdateLayout();window.WindowState=WindowState.Maximized;window.UpdateLayout();IntPtr handle=new WindowInteropHelper(window).Handle;MonitorInfo monitor;Rect native;check(Monitor(handle,out monitor)&&GetWindowRect(handle,out native),"native monitor geometry available");GetWindowRect(handle,out native);check(native.Left>=monitor.Work.Left&&native.Top>=monitor.Work.Top&&native.Right<=monitor.Work.Right&&native.Bottom<=monitor.Work.Bottom,"maximized window contained in monitor work area");var footer=FindFooter(window);check(footer!=null,"footer button exists");var location=footer.TransformToAncestor(window).Transform(new System.Windows.Point(0,0));check(location.Y>=0&&location.Y+footer.ActualHeight<=window.ActualHeight,"footer is inside maximized client layout");var footerBottom=footer.PointToScreen(new System.Windows.Point(0,footer.ActualHeight));check(footerBottom.Y<=monitor.Work.Bottom,"footer screen position stays above taskbar");window.WindowState=WindowState.Normal;window.UpdateLayout();check(Math.Abs(window.Width-900)<1&&Math.Abs(window.Height-650)<1,"restore preserves normal dimensions");window.SetView("List");window.WindowState=WindowState.Maximized;window.UpdateLayout();location=footer.TransformToAncestor(window).Transform(new System.Windows.Point(0,0));check(location.Y+footer.ActualHeight<=window.ActualHeight,"footer remains visible in maximized list view");window.Close();OptionsStore.Save(new ViewSettings{HasBounds=true,Width=900,Height=650,Left=100,Top=100,Maximized=true});var startup=new MainWindow(library);startup.Show();startup.UpdateLayout();handle=new WindowInteropHelper(startup).Handle;Monitor(handle,out monitor);GetWindowRect(handle,out native);footer=FindFooter(startup);footerBottom=footer.PointToScreen(new System.Windows.Point(0,footer.ActualHeight));check(startup.WindowState==WindowState.Maximized&&native.Bottom<=monitor.Work.Bottom&&footerBottom.Y<=monitor.Work.Bottom,"startup maximized preference keeps footer on screen");TestDialogs(startup,check);startup.Close();File.WriteAllText(Path.Combine(root,"window-bounds-test-results.txt"),"PASS: "+count+" window geometry checks");return 0;}catch(Exception ex){File.WriteAllText(Path.Combine(root,"window-bounds-test-results.txt"),ex.ToString());return 1;}}
 static System.Windows.Controls.Button FindFooter(DependencyObject root){var button=root as System.Windows.Controls.Button;if(button!=null&&System.Windows.Automation.AutomationProperties.GetName(button)=="More options")return button;for(int i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);i++){button=FindFooter(System.Windows.Media.VisualTreeHelper.GetChild(root,i));if(button!=null)return button;}return null;}
}
}
