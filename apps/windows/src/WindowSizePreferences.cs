using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Interop;
namespace NCF {
public static class WindowSizePreferences {
 static readonly object gate=new object();
 static string PreferencePath {get{
#if CLOSE_REGRESSION
  if(TemporarySession.RegressionRoot!=null)return Path.Combine(TemporarySession.RegressionRoot,"window-size.preferences");
#endif
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NCF Image Upscaler","window-size.preferences");
 }}
 public static bool Valid(Size size){return !Double.IsNaN(size.Width)&&!Double.IsInfinity(size.Width)&&!Double.IsNaN(size.Height)&&!Double.IsInfinity(size.Height)&&size.Width>0&&size.Height>0&&size.Width<=100000&&size.Height<=100000;}
 public static Size Read(){lock(gate){try{string[] lines=File.ReadAllLines(PreferencePath,Encoding.UTF8);if(lines.Length!=2)return new Size(1296,839);var size=new Size(Double.Parse(lines[0],CultureInfo.InvariantCulture),Double.Parse(lines[1],CultureInfo.InvariantCulture));return Valid(size)?size:new Size(1296,839);}catch{return new Size(1296,839);}}}
 public static bool TrySave(Size size){if(!Valid(size))return false;lock(gate){string temp=null;try{string path=PreferencePath;Directory.CreateDirectory(Path.GetDirectoryName(path));temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllLines(temp,new[]{size.Width.ToString("R",CultureInfo.InvariantCulture),size.Height.ToString("R",CultureInfo.InvariantCulture)},new UTF8Encoding(false));if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);return true;}catch{return false;}finally{if(temp!=null)try{File.Delete(temp);}catch{}}}}
 public static Rect Centered(Size size,Rect work){
  if(!Valid(size))size=new Size(1296,839);
  if(work.IsEmpty||Double.IsNaN(work.Width)||Double.IsNaN(work.Height)||Double.IsInfinity(work.Width)||Double.IsInfinity(work.Height)||work.Width<=0||work.Height<=0)return Rect.Empty;
  double factor=Math.Min(1,Math.Min(work.Width/size.Width,work.Height/size.Height));double width=size.Width*factor,height=size.Height*factor;
  return new Rect(work.Left+(work.Width-width)/2,work.Top+(work.Height-height)/2,width,height);
 }
 public static Size Capture(Window window){var bounds=window.WindowState==WindowState.Normal?new Rect(0,0,window.ActualWidth,window.ActualHeight):window.RestoreBounds;var size=bounds.IsEmpty?Size.Empty:bounds.Size;return !size.IsEmpty&&Valid(size)?size:new Size(window.Width,window.Height);}
 public static void Restore(Window window,HwndSource host,Size requested){
  MaximizedBounds.MonitorInfo info;Rect work;
  if(MaximizedBounds.TryGetMonitor(host.Handle,out info)&&host.CompositionTarget!=null){var transform=host.CompositionTarget.TransformFromDevice;work=new Rect(transform.Transform(new Point(info.Work.Left,info.Work.Top)),transform.Transform(new Point(info.Work.Right,info.Work.Bottom)));}
  else work=SystemParameters.WorkArea;
  var placement=Centered(requested,work);if(placement.IsEmpty)return;
  // A smaller work area must win over the usual UI minimum, including both axes.
  window.MinWidth=Math.Min(window.MinWidth,placement.Width);window.MinHeight=Math.Min(window.MinHeight,placement.Height);
  window.WindowStartupLocation=WindowStartupLocation.Manual;window.Width=placement.Width;window.Height=placement.Height;window.Left=placement.Left;window.Top=placement.Top;
 }
}
}
