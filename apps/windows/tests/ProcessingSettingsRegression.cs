using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NCF;
class ProcessingSettingsRegression {
 static int checks;static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;static string root,bundle;
 static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;Console.WriteLine("PASS "+name);}
 static object Field(object o,string name){return o.GetType().GetField(name,flags).GetValue(o);}static void Set(object o,string name,object v){o.GetType().GetField(name,flags).SetValue(o,v);}
 static void Pump(){var f=new DispatcherFrame();var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};t.Tick+=delegate{t.Stop();f.Continue=false;};t.Start();Dispatcher.PushFrame(f);}
 static void Wait(Func<bool> value){var watch=System.Diagnostics.Stopwatch.StartNew();while(!value()&&watch.Elapsed.TotalSeconds<60)Pump();if(!value())throw new Exception("Bounded wait failed");}
 static void Run(Task task){Wait(()=>task.IsCompleted);task.GetAwaiter().GetResult();Pump();}
 static object Call(MainWindow w,string name,params object[] a){return w.GetType().GetMethod(name,flags).Invoke(w,a);}
 static Dictionary<string,object> Card(int id,string name){return new Dictionary<string,object>{{"device_id",id},{"device_name",name},{"vendor_id",4318},{"hardware_id",99},{"software",false},{"dedicated_bytes",2L*1024*1024*1024}};}
 static Dictionary<string,object> Inventory(params Dictionary<string,object>[] rows){return new Dictionary<string,object>{{"adapters",rows}};}
 static List<FrameworkElement> Tree(DependencyObject root){var found=new List<FrameworkElement>();var e=root as FrameworkElement;if(e!=null)found.Add(e);foreach(var child in LogicalTreeHelper.GetChildren(root)){var d=child as DependencyObject;if(d!=null)found.AddRange(Tree(d));}return found;}
 static MainWindow Window(Dictionary<string,object> inventory){var w=new MainWindow(null);Set(w,"bundle",bundle);w.HardwareInventoryOverride=()=>Task.FromResult(inventory);w.GpuCapabilityOverride=()=>Task.FromResult(true);w.ErrorOverride=msg=>{throw new Exception(msg);};w.DecisionOverride=(t,m,b)=>0;w.Show();Wait(()=>!(bool)Field(w,"gpuChecking"));return w;}
 static void Save(ProcessingOptions options){string error;Check(ProcessingPreferences.TrySave(options,out error),"Atomic settings save");}
 static void Change(MainWindow w,int index,bool diagnostic){
  w.ProcessingSettingsCreatedOverride=dialog=>{dialog.Loaded+=async delegate{
   await Task.Delay(20);var tree=Tree(dialog);dialog.UpdateLayout();
   var retryControl=(CheckBox)tree.Single(e=>e.Name=="CpuRetry");var collectControl=(CheckBox)tree.Single(e=>e.Name=="RecordDiagnostics");var state=(TextBlock)tree.Single(e=>e.Name=="CurrentProcessingDevice");var export=(Button)tree.Single(e=>e.Name=="ExportReport");var folder=(Button)tree.Single(e=>e.Name=="OpenReportFolder");var models=(Button)tree.Single(e=>e.Name=="ManageModels");var saveButton=(Button)tree.Single(e=>e.Name=="SaveProcessingSettings");
   Check(retryControl.Foreground==dialog.Foreground&&collectControl.Foreground==dialog.Foreground,"Settings checkbox text uses the active appearance foreground");
   Check(!tree.OfType<Expander>().Any(),"More options expander removed");
   Check(retryControl.IsVisible&&retryControl.TranslatePoint(new Point(0,0),dialog).Y>=state.TranslatePoint(new Point(0,state.ActualHeight),dialog).Y&&retryControl.TranslatePoint(new Point(0,retryControl.ActualHeight),dialog).Y<collectControl.TranslatePoint(new Point(0,0),dialog).Y,"Retry checkbox is below current device and above diagnostics");
   Check(Math.Abs(export.TranslatePoint(new Point(0,0),dialog).Y-folder.TranslatePoint(new Point(0,0),dialog).Y)<1&&folder.TranslatePoint(new Point(0,0),dialog).X>export.TranslatePoint(new Point(export.ActualWidth,0),dialog).X,"Open report folder is right of Export in the same row");
   Check(models.IsVisible&&models.TranslatePoint(new Point(0,0),dialog).Y>export.TranslatePoint(new Point(0,export.ActualHeight),dialog).Y,"Manage models is visible below diagnostics");
   Check(!tree.OfType<TextBlock>().Any(t=>t.Text.Contains("dedicated memory")||t.Text.StartsWith("Last result:")||t.Text.StartsWith("GPU is available:")),"Technical hardware/memory/backend text removed");
   Check(dialog.ActualHeight<=420,"Default Settings is compact (at most 420 DIPs including title)");
   Check(tree.OfType<TextBlock>().Where(t=>t.IsVisible).All(t=>t.Text.Length<110),"Default view uses short text instead of technical paragraphs");
   var visual=(FrameworkElement)dialog.Content;var render=new RenderTargetBitmap((int)Math.Ceiling(visual.ActualWidth),(int)Math.Ceiling(visual.ActualHeight),96,96,PixelFormats.Pbgra32);var drawing=new DrawingVisual();using(var context=drawing.RenderOpen())context.DrawRectangle(new VisualBrush(visual),null,new Rect(0,0,visual.ActualWidth,visual.ActualHeight));render.Render(drawing);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(render));using(var f=File.Create(Path.Combine(root,diagnostic?"settings-light-component.png":"settings-studio-component.png")))png.Save(f);
   dialog.MaxHeight=Math.Min(dialog.MaxHeight,300);await Task.Delay(20);dialog.UpdateLayout();
   var body=(ScrollViewer)tree.Single(e=>e.Name=="SettingsBody");var bottom=saveButton.TranslatePoint(new Point(0,saveButton.ActualHeight),dialog).Y;
   Check(dialog.ActualHeight<=300.01&&bottom<=dialog.ActualHeight&&saveButton.IsVisible,"Small work area caps dialog height and keeps Save visible");
   Check(body.ScrollableHeight>0,"Body scrolls within the bounded window");
   Check(retryControl.IsVisible,"Retry remains available without opening a hidden section");
   var select=(ComboBox)tree.Single(e=>e.Name=="ProcessingDevice");select.SelectedIndex=index;collectControl.IsChecked=diagnostic;saveButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  };};
  var settings=(Button)Field(w,"settingsButton");Check(settings.IsVisible&&LogicalTreeHelper.GetParent(settings)!=null&&Convert.ToString(settings.Content).StartsWith("Settings"),"Settings is the visible toolbar button");settings.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait(()=>!(bool)Field(w,"gpuChecking"));
 }
 static void DeviceChoiceRegressions(){
  MainWindow current=null;string modelFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"resources/models.json");string originalManifest=File.ReadAllText(modelFile),previousRoot=ModelStore.Root;
  try{
   ModelStore.Root=Path.Combine(root,"controlled-shortcut-cache");Directory.CreateDirectory(ModelStore.Root);byte[] bytes=System.Text.Encoding.UTF8.GetBytes("NOT ONNX: controlled worker-argument fixture");string sha;using(var hash=System.Security.Cryptography.SHA256.Create())sha=BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
   var spec=new ModelSpec{id="fast",name="Controlled Fast",repository="controlled/no-network",revision=new string('0',40),file="model.onnx",bytes=bytes.Length,sha256=sha,native_scale=4};File.WriteAllText(modelFile,new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new[]{spec}));File.WriteAllBytes(Path.Combine(ModelStore.Root,spec.LocalName),bytes);
   var card=Card(1,"Named GPU");string key=ProcessingPreferences.AdapterKey(card);Save(new ProcessingOptions{DeviceMode="gpu",DeviceKey=key});current=Window(Inventory(card));Change(current,1,false);
   var toggle=(System.Windows.Controls.Primitives.ToggleButton)Field(current,"gpuToggle");toggle.IsChecked=true;toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(ProcessingPreferences.Read().DeviceMode=="gpu"&&ProcessingPreferences.Read().DeviceKey==key,"Named GPU to Settings CPU to toolbar On retains explicit descriptor");
   Check((int)Field(current,"selectedDeviceId")==1&&Convert.ToString(Call(current,"FriendlyDeviceStatus")).Contains("Named GPU"),"Toolbar On label and available adapter agree after CPU selection");
   string image=Path.Combine(root,"controlled-shortcut.png");var pixels=new byte[17*13*3];var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(17,13,96,96,PixelFormats.Bgr24,null,pixels,17*3)));using(var file=File.Create(image))encoder.Save(file);
   Run((Task)Call(current,"OpenPath",image));((ComboBox)Field(current,"model")).SelectedIndex=2;((ComboBox)Field(current,"scale")).SelectedIndex=0;string[] requested=null;current.WorkerArgumentsOverride=args=>requested=args;Run((Task)Call(current,"Enhance"));
   Check(requested!=null&&requested[Array.IndexOf(requested,"--device-id")+1]=="1"&&requested[Array.IndexOf(requested,"--backend")+1]=="auto","Enhance requests the same named adapter after toolbar On (controlled worker hook)");current.ForceTestClose();current=null;
   current=Window(Inventory(Card(7,"Named GPU")));Check((int)Field(current,"selectedDeviceId")==7&&Convert.ToString(Field(current,"processingMode"))=="gpu"&&Convert.ToString(Call(current,"FriendlyDeviceStatus")).Contains("Named GPU"),"Reopen resolves toolbar-restored named GPU despite changed ordinal");current.ForceTestClose();current=null;
   foreach(int target in new[]{1,0}){
    Save(new ProcessingOptions{DeviceMode="gpu",DeviceKey=key});current=Window(Inventory(card));var pending=new TaskCompletionSource<Dictionary<string,object>>();current.HardwareInventoryOverride=()=>pending.Task;var owner=current;
    owner.ProcessingSettingsCreatedOverride=dialog=>{dialog.Loaded+=async delegate{
     var tree=Tree(dialog);var devices=(ComboBox)tree.Single(e=>e.Name=="ProcessingDevice");devices.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,System.Windows.Input.MouseButton.Left){RoutedEvent=System.Windows.Input.Mouse.PreviewMouseDownEvent});devices.SelectedIndex=target;pending.SetResult(Inventory(card));var timeout=System.Diagnostics.Stopwatch.StartNew();while(devices.Items.Count<3&&timeout.Elapsed.TotalSeconds<5)await Task.Delay(10);Check(devices.Items.Count==3,"Deferred inventory completed within deadline");
     Check(devices.SelectedIndex==target,"Late inventory preserves user's "+(target==1?"CPU":"Automatic")+" choice");((Button)tree.Single(e=>e.Name=="SaveProcessingSettings")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    };};((Button)Field(owner,"settingsButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait(()=>!(bool)Field(owner,"gpuChecking"));Check(ProcessingPreferences.Read().DeviceMode==(target==1?"cpu":"auto"),"Deferred inventory Save persists requested mode");owner.ForceTestClose();current=null;
   }
  }finally{if(current!=null)current.ForceTestClose();File.WriteAllText(modelFile,originalManifest);ModelStore.Root=previousRoot;}
 }
 [STAThread]static int Run(string[] args){MainWindow w=null;try{root=Path.GetFullPath(args[0]);bundle=Path.GetFullPath(args[1]);Directory.CreateDirectory(root);TemporarySession.RegressionRoot=Path.Combine(root,"isolated preferences");Directory.CreateDirectory(TemporarySession.RegressionRoot);ModelStore.Root=Path.GetFullPath(args[2]);
 Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"resources"));File.Copy(Path.Combine(bundle,"resources/models.json"),Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"resources/models.json"),true);
 var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());var initial=ProcessingPreferences.Read();Check(!initial.Diagnostics&&initial.DeviceMode=="auto"&&initial.AllowCpuRetry,"Diagnostics OFF by default; existing auto/retry defaults retained");Check(!File.Exists(Path.Combine(TemporarySession.RegressionRoot,"processing.preferences")),"Reading default creates no settings or diagnostics file");
 var adapter=Card(1,"Synthetic GPU");string key=ProcessingPreferences.AdapterKey(adapter);Check(ProcessingPreferences.ResolveAdapter(key,new[]{Card(7,"Synthetic GPU")})==7,"Changed ordinal resolves by hardware descriptor");Check(ProcessingPreferences.ResolveAdapter(key,new[]{Card(0,"Other GPU")})==-1,"Missing adapter does not silently select another GPU");Check(ProcessingPreferences.ResolveAdapter(key,new[]{Card(0,"Synthetic GPU"),Card(3,"Synthetic GPU")})==-1,"Identical ambiguous adapters rejected safely");
 Save(new ProcessingOptions{DeviceMode="gpu",DeviceKey=key,Diagnostics=false});w=Window(Inventory(Card(7,"Synthetic GPU")));Check((int)Field(w,"selectedDeviceId")==7&&(bool)Field(w,"gpuAvailable"),"New window resolves saved card despite ordinal change");w.ForceTestClose();w=null;
 w=Window(Inventory(Card(0,"Other GPU")));Check(!(bool)Field(w,"gpuAvailable")&&Convert.ToString(Field(w,"deviceStatus")).Contains("unavailable"),"Unavailable saved GPU activates CPU with explanation");w.ForceTestClose();w=null;
 w=Window(Inventory(Card(0,"Synthetic GPU"),Card(3,"Synthetic GPU")));Check(!(bool)Field(w,"gpuAvailable")&&Convert.ToString(Field(w,"deviceStatus")).Contains("ambiguous"),"Ambiguous saved GPU activates CPU with explanation");w.ForceTestClose();w=null;
 Save(new ProcessingOptions{DeviceMode="cpu",Diagnostics=false});w=Window(Inventory(adapter));Check(((System.Windows.Controls.Primitives.ToggleButton)Field(w,"gpuToggle")).IsChecked!=true&&!(bool)Field(w,"diagnosticsEnabled"),"CPU preference and diagnostic OFF survive reopening");Check(Convert.ToString(Field(w,"deviceStatus")).Contains("CPU is selected"),"CPU setting has readable status");
 if(args.Length>3&&args[3]=="policy-only"){
  Change(w,1,true);Check(ProcessingPreferences.Read().Diagnostics,"Controlled Settings entry saves opt-in");
  Call(w,"ApplyAppearance",2);Change(w,1,false);Check(!ProcessingPreferences.Read().Diagnostics,"Controlled Settings entry returns diagnostics to OFF");
  Check(!Directory.Exists(Path.Combine(AppPaths.DataRoot,"diagnostics")),"Controlled OFF/ON preference checks do not create image reports");w.ForceTestClose();w=null;
  DeviceChoiceRegressions();Console.WriteLine(checks+" controlled policy/layout checks; no network, user model or inference");return 0;
 }
 string dir=Path.Combine(root,"images");Directory.CreateDirectory(dir);string source=Path.Combine(dir,"Цветной образец с пробелами.png");byte[] pixels=new byte[17*13*4];for(int i=0;i<pixels.Length;i+=4){pixels[i]=30;pixels[i+1]=100;pixels[i+2]=200;pixels[i+3]=(byte)((i/4)%255);}var bmp=BitmapSource.Create(17,13,96,96,PixelFormats.Bgra32,null,pixels,17*4);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(source))encoder.Save(f);var original=File.ReadAllBytes(source);
 Run((Task)Call(w,"OpenPath",source));((ComboBox)Field(w,"model")).SelectedIndex=2;((ComboBox)Field(w,"scale")).SelectedIndex=0;
 Run((Task)Call(w,"Enhance"));string reportDir=Path.Combine(AppPaths.DataRoot,"diagnostics");Check(!Directory.Exists(reportDir),"Actual default-OFF Enhance creates no diagnostic report directory");Check(File.Exists(Convert.ToString(Field(w,"resultPath"))),"Default-OFF real CPU Fast produced PNG");string firstResult=Convert.ToString(Field(w,"resultPath"));
 Change(w,1,true);Check(ProcessingPreferences.Read().Diagnostics&&(bool)Field(w,"diagnosticsEnabled"),"Settings dialog saves diagnostic ON");Run((Task)Call(w,"Enhance"));Check(Directory.GetFiles(reportDir,"*.jsonl").Length==1,"ON Enhance records exactly one attempt");string log=File.ReadAllText(Directory.GetFiles(reportDir,"*.jsonl")[0]);Check(log.Contains("tile_written")&&log.Contains("guard_exit")&&log.Contains("completed"),"ON path records actual detailed worker data and success");
 Call(w,"ApplyAppearance",2);Change(w,1,false);Check(!ProcessingPreferences.Read().Diagnostics,"Settings dialog saves OFF again");Run((Task)Call(w,"Enhance"));Check(Directory.GetFiles(reportDir,"*.jsonl").Length==1&&File.ReadAllText(Directory.GetFiles(reportDir,"*.jsonl")[0])==log,"Turning OFF stops new diagnostic collection and preserves older report");Check(DiagnosticAttempt.Export(reportDir,Path.Combine(root,"previous-report.zip"))==1,"Old reports remain exportable while diagnostic collection is OFF");string legacy=(string)typeof(MainWindow).GetProperty("LegacyReportRoot",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null,null);Directory.CreateDirectory(legacy);File.Copy(Directory.GetFiles(reportDir,"*.jsonl")[0],Path.Combine(legacy,Guid.NewGuid().ToString("N")+".jsonl"));int exported=(int)typeof(MainWindow).GetMethod("ExportProcessingReports",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{Path.Combine(root,"including-legacy.zip")});Check(exported==2&&Directory.GetFiles(legacy).Length==1,"Export includes older Diagnostics-app reports without moving or deleting them");Check(original.SequenceEqual(File.ReadAllBytes(source)),"Source remains byte-identical through OFF/ON/OFF enhancements");
 w.ForceTestClose();w=null;w=Window(Inventory(adapter));Check(!(bool)Field(w,"diagnosticsEnabled")&&Convert.ToString(Field(w,"processingMode"))=="cpu","Reopened window uses saved OFF and CPU");w.ForceTestClose();w=null;
 // Real capability process must obey the same opt-in policy (inventory selection above is controlled).
 Save(new ProcessingOptions{DeviceMode="auto",Diagnostics=false});w=new MainWindow(null);Set(w,"bundle",bundle);w.Show();Wait(()=>!(bool)Field(w,"gpuChecking"));w.ForceTestClose();w=null;Check(Directory.GetFiles(reportDir,"*.jsonl").Length==1,"Actual capability process creates no diagnostic report when OFF");
 Save(new ProcessingOptions{DeviceMode="auto",Diagnostics=true});w=new MainWindow(null);Set(w,"bundle",bundle);w.Show();Wait(()=>!(bool)Field(w,"gpuChecking"));w.ForceTestClose();w=null;Check(Directory.GetFiles(reportDir,"*.jsonl").Length==2,"Actual capability process records a report only after opt-in");
 Save(new ProcessingOptions{DeviceMode="auto",Diagnostics=false});w=new MainWindow(null);Set(w,"bundle",bundle);w.Show();Wait(()=>!(bool)Field(w,"gpuChecking"));w.ForceTestClose();w=null;Check(Directory.GetFiles(reportDir,"*.jsonl").Length==2,"Later OFF capability process stops new collection again");
 // Re-enable explicitly and prove a new process reads the stored toggle.
 Save(new ProcessingOptions{DeviceMode="cpu",Diagnostics=true});var child=new System.Diagnostics.ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,"read "+"\""+TemporarySession.RegressionRoot+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};using(var p=System.Diagnostics.Process.Start(child)){string value=p.StandardOutput.ReadToEnd();p.WaitForExit();Check(p.ExitCode==0&&value.Trim()=="cpu:True","Fresh process reads saved device and diagnostic opt-in");}
 Console.WriteLine(checks+" checks; controlled device inventory/WPF choices + actual small CPU inference, no native desktop input/GPU compatibility claim");return 0;
 }catch(Exception error){Console.Error.WriteLine(error);return 1;}finally{if(w!=null)w.ForceTestClose();}}
 [STAThread]public static int Main(string[] args){if(args.Length>0&&args[0]=="read"){TemporarySession.RegressionRoot=args[1];var options=ProcessingPreferences.Read();Console.WriteLine(options.DeviceMode+":"+options.Diagnostics);return 0;}return Run(args);}
}
