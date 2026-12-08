using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using NCF;
class WindowSizeRegression {
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out MaximizedBounds.Rect rect);
 static int count;static void Check(bool value,string name){if(!value)throw new Exception(name);Console.WriteLine("PASS "+name);count++;}
 static bool Near(double a,double b){return Math.Abs(a-b)<.01;}
 static void Pump(){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
 static void Until(Func<bool> value){var clock=System.Diagnostics.Stopwatch.StartNew();while(!value()&&clock.Elapsed.TotalSeconds<5)Pump();Check(value(),"Bounded close completion");}
 [STAThread]static int Main(string[] args){MainWindow a=null,b=null;try{string root=Path.GetFullPath(args[0]);Directory.CreateDirectory(root);TemporarySession.RegressionRoot=root;string file=Path.Combine(root,"window-size.preferences");
 Check(WindowSizePreferences.Read()==new Size(1296,839),"Absent setting uses existing default");Check(!File.Exists(file),"Reading default never writes settings");
 foreach(var size in new[]{new Size(800,600),new Size(2000,1000),new Size(1000,2000)})foreach(var work in new[]{new Rect(0,0,1920,1040),new Rect(-1280,40,1280,680),new Rect(0,0,640,480)}){var fit=WindowSizePreferences.Centered(size,work);Check(fit.Width<=work.Width+.001&&fit.Height<=work.Height+.001&&work.Contains(fit),"Fit inside work area, including negative coordinates "+count);Check(Near(fit.Width/fit.Height,size.Width/size.Height),"Proportional shrink "+count);Check(Near(fit.X+fit.Width/2,work.X+work.Width/2)&&Near(fit.Y+fit.Height/2,work.Y+work.Height/2),"Centered in work area "+count);Check(fit.Width<=size.Width+.001&&fit.Height<=size.Height+.001,"Never enlarge saved window "+count);}
 Check(WindowSizePreferences.TrySave(new Size(1200,700))&&WindowSizePreferences.Read()==new Size(1200,700),"Size persisted to disk");Check(!WindowSizePreferences.TrySave(new Size(Double.NaN,700))&&WindowSizePreferences.Read()==new Size(1200,700),"Nonfinite size cannot replace valid preference");
 File.WriteAllText(file,"NaN\n600");Check(WindowSizePreferences.Read()==new Size(1296,839),"Corrupt preference falls back safely");Check(WindowSizePreferences.TrySave(new Size(1180.37,690.21)),"Valid preference atomically repairs corrupt file");Check(Directory.GetFiles(root,"*.tmp").Length==0,"No partial preference left");
 var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());a=new MainWindow(null);a.GpuCapabilityOverride=()=>Task.FromResult(false);a.Show();Pump();
 Check(a.WindowState==WindowState.Normal,"New windows start normal rather than restoring maximize state");var expected=new Size(a.ActualWidth,a.ActualHeight);Check(WindowSizePreferences.Read()==new Size(1180.37,690.21),"Opening does not overwrite saved dimensions");
 MaximizedBounds.MonitorInfo info;var host=(HwndSource)PresentationSource.FromVisual(a);Check(MaximizedBounds.TryGetMonitor(host.Handle,out info),"Actual HWND monitor queried");var transform=host.CompositionTarget.TransformFromDevice;var workRect=new Rect(transform.Transform(new Point(info.Work.Left,info.Work.Top)),transform.Transform(new Point(info.Work.Right,info.Work.Bottom)));
 MaximizedBounds.Rect native;GetWindowRect(host.Handle,out native);Console.WriteLine("TRACE center logical="+a.Left+","+a.Top+","+a.ActualWidth+","+a.ActualHeight+" work="+workRect+" physical="+native.Left+","+native.Top+","+native.Right+","+native.Bottom+" transform="+transform);
 // Native origin and extent are independently rounded to integer physical pixels.
 // Keep exact DIP assertions for pure geometry above; verify the realized HWND here.
 Check(native.Left>=info.Work.Left&&native.Top>=info.Work.Top&&native.Right<=info.Work.Right&&native.Bottom<=info.Work.Bottom,"Actual HWND remains inside the taskbar-free work area");
 Check(Math.Abs((native.Left+native.Right-info.Work.Left-info.Work.Right)/2.0)<=1&&Math.Abs((native.Top+native.Bottom-info.Work.Top-info.Work.Bottom)/2.0)<=1,"Actual HWND centered within one physical pixel");
 a.SetTestState(Path.Combine(root,"исходник с пробелами.png"),Path.Combine(root,"result.png"),false);a.DecisionOverride=(title,message,buttons)=>2;a.Width=Math.Max(a.MinWidth,a.Width-20);a.Close();Pump();Check(File.Exists(file)&&WindowSizePreferences.Read()==new Size(1180.37,690.21),"Cancelled close leaves saved setting unchanged");Check(a.IsVisible,"Cancelled close keeps current window");
 expected=new Size(a.ActualWidth,a.ActualHeight);a.ForceTestClose();Check(WindowSizePreferences.Read()==expected,"Only actual closed window updates remembered dimensions");a=null;
 b=new MainWindow(null);Check(Near(b.Width,expected.Width)&&Near(b.Height,expected.Height),"Next window reads latest closed window size");b.GpuCapabilityOverride=()=>Task.FromResult(false);b.Show();Pump();var restore=new Size(b.ActualWidth,b.ActualHeight);b.WindowState=WindowState.Maximized;Pump();Check(WindowSizePreferences.Capture(b)==restore,"Maximized window captures normal restore bounds");b.ForceTestClose();b=null;Check(WindowSizePreferences.Read()==restore,"Closing maximized window persists normal size");
 Check(WindowSizePreferences.TrySave(new Size(2000,2000)),"Oversized square preference stored for small-screen scenario");b=new MainWindow(null);b.GpuCapabilityOverride=()=>Task.FromResult(false);b.Show();Pump();var bHost=(HwndSource)PresentationSource.FromVisual(b);MaximizedBounds.TryGetMonitor(bHost.Handle,out info);transform=bHost.CompositionTarget.TransformFromDevice;workRect=new Rect(transform.Transform(new Point(info.Work.Left,info.Work.Top)),transform.Transform(new Point(info.Work.Right,info.Work.Bottom)));Console.WriteLine("TRACE size="+b.Width+","+b.Height+" actual="+b.ActualWidth+","+b.ActualHeight+" min="+b.MinWidth+","+b.MinHeight+" work="+workRect+" transform="+transform);Check(b.ActualWidth<=workRect.Width+.01&&b.ActualHeight<=workRect.Height+.01&&Near(b.ActualWidth,b.ActualHeight),"Actual oversized window fits proportionally despite default minimums");b.ForceTestClose();b=null;
 Console.WriteLine(count+" assertions; pure geometry, isolated settings and controlled WPF lifecycle/real HWND; no native keyboard input/inference");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{if(a!=null)a.ForceTestClose();if(b!=null)b.ForceTestClose();}}
}
