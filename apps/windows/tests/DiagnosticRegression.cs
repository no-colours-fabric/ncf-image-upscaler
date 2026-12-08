using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using NCF;
class DiagnosticRegression {
 static int checks;static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+(++checks)+" "+name);}
 static object Field(object o,string name){return o.GetType().GetField(name,flags).GetValue(o);}
 static void Set(object o,string name,object value){o.GetType().GetField(name,flags).SetValue(o,value);}
 static object Call(object o,string name,params object[] args){return o.GetType().GetMethod(name,flags).Invoke(o,args);}
 static void Pump(){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
 static void Until(Func<bool> condition){var watch=System.Diagnostics.Stopwatch.StartNew();while(!condition()&&watch.ElapsedMilliseconds<5000)Pump();Check(condition(),"Bounded dispatcher completion");}
 [STAThread]static int Main(string[] args){MainWindow window=null;try{
  string root=Path.GetFullPath(args[0]);Directory.CreateDirectory(root);TemporarySession.RegressionRoot=Path.Combine(root,"sessions");Directory.CreateDirectory(TemporarySession.RegressionRoot);
  string reports=Path.Combine(root,"reports"),input=Path.Combine(root,"Мои фото с пробелами.png"),output=Path.Combine(root,"новый результат.png");
  using(var attempt=new DiagnosticAttempt(reports,input,output,"photo",2,"auto",3,false,root)){
   Check(attempt.Clean("error in "+input).IndexOf("Мои фото",StringComparison.OrdinalIgnoreCase)<0,"Unicode full input path redacted");
   Check(!attempt.Clean("failed "+Path.GetFileName(input)).Contains("Мои фото"),"Unicode basename with spaces redacted");
   Check(!attempt.Clean(@"error at \\private-server\shared folder\hidden.png").Contains("private-server"),"UNC path redacted");
   Check(!attempt.Clean("from /home/private-user/photo.png").Contains("private-user"),"Unix exception path redacted");
   attempt.Record(new Dictionary<string,object>{{"event","completed"},{"path",output},{"input",input},{"backend","GPU DirectML"},{"node_events",new Dictionary<string,object>{{"DmlExecutionProvider",70},{"CPUExecutionProvider",3}}},{"width",1920},{"height",1080}});
   attempt.Record(new Dictionary<string,object>{{"event","error"},{"message","OOM allocating "+input+" 0x8007000E private file.png"},{"error_type","RuntimeError"}});
   attempt.Record(new Dictionary<string,object>{{"event","cancel_requested"}});
  }
  Check(Directory.GetFiles(reports,"*.jsonl").Length==1,"Attempt persists after disposal");string lines=File.ReadAllText(Directory.GetFiles(reports,"*.jsonl")[0]);
  Check(!lines.Contains("Мои фото")&&!lines.Contains("новый результат")&&!lines.Contains("private file"),"Exception text reduced to category/codes, no private names");
  Check(lines.Contains("memory")&&lines.Contains("0x8007000E"),"Memory category and HRESULT retained");
  Check(lines.Contains("DmlExecutionProvider")&&lines.Contains("70"),"Measured provider node counts retained");
  Check(lines.Contains("attempt_end")&&lines.Contains("cancel_requested"),"Cancellation and terminal record retained");
  File.WriteAllText(Path.Combine(reports,"raw.log"),"DO NOT EXPORT private log");File.WriteAllText(Path.Combine(reports,"private image.png"),"DO NOT EXPORT image");File.WriteAllText(Path.Combine(reports,"unrelated.jsonl"),"DO NOT EXPORT unrelated file");
  string zip=Path.Combine(root,"report.zip");Check(DiagnosticAttempt.Export(reports,zip)==1,"One report exported");
  using(var archive=ZipFile.OpenRead(zip)){Check(archive.Entries.Count==2&&archive.Entries.All(e=>e.FullName=="README.txt"||e.FullName=="attempt-01.jsonl"),"ZIP exact allowlist: README and normalized attempt only");using(var reader=new StreamReader(archive.GetEntry("attempt-01.jsonl").Open())){string value=reader.ReadToEnd();Check(!value.Contains(input)&&!value.Contains("private image")&&!value.Contains(Environment.MachineName),"ZIP redaction persists on export");}}
  string protectedFile=Path.Combine(root,"existing.zip");File.WriteAllText(protectedFile,"keep existing");bool refused=false;try{DiagnosticAttempt.Export(reports,protectedFile);}catch(IOException){refused=true;}Check(refused&&File.ReadAllText(protectedFile)=="keep existing","Export never overwrites existing file");
  var parse=typeof(MainWindow).GetMethod("ParseGpuProbeOutput",BindingFlags.NonPublic|BindingFlags.Static);
  var noisy=(Dictionary<string,object>)parse.Invoke(null,new object[]{"ORT initialization warning\n{\"available\":false,\"reason\":\"0x8007000E\"}\n"});Check(!(bool)noisy["available"]&&Convert.ToString(noisy["reason"])=="0x8007000E","Probe result survives ORT non-JSON stdout diagnostics");
  var success=(Dictionary<string,object>)parse.Invoke(null,new object[]{"{\"available\":true}\n"});Check((bool)success["available"],"Normal probe JSON remains supported");
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
  window=new MainWindow(null);window.GpuCapabilityOverride=()=>Task.FromResult(true);window.Show();Until(()=>!(bool)Field(window,"gpuChecking"));
  var old=new TaskCompletionSource<bool>();window.GpuCapabilityOverride=()=>old.Task;var stale=(Task)Call(window,"DetectGpu");Call(window,"SelectDiagnosticAdapter",-1,false);Check(!(bool)Field(window,"gpuChecking")&&Convert.ToString(typeof(MainWindow).GetProperty("GpuBackend",flags).GetValue(window,null))=="cpu","Explicit CPU reference active immediately");old.SetResult(true);Until(()=>stale.IsCompleted);Check(((ToggleButton)Field(window,"gpuToggle")).IsChecked!=true,"Stale GPU completion cannot override CPU selection");
  var selected=new TaskCompletionSource<bool>();window.GpuCapabilityOverride=()=>selected.Task;Call(window,"SelectDiagnosticAdapter",4,false);Check((int)Field(window,"selectedDeviceId")==4&&(bool)Field(window,"gpuChecking"),"Adapter ID preserved without renumbering; preparation gate active");selected.SetResult(true);Until(()=>!(bool)Field(window,"gpuChecking"));Check((bool)Field(window,"gpuAvailable")&&!(bool)Field(window,"allowCpuRetry"),"Selected adapter available with explicit retry policy");
  window.SetTestState(input,output,true);Call(window,"SelectDiagnosticAdapter",9,true);Check((int)Field(window,"selectedDeviceId")==4,"Adapter selection cannot change an active attempt");window.SetTestState(input,output,false);
  window.ForceTestClose();Check((bool)Field(window,"windowClosed"),"Diagnostic window closes through existing lifecycle");window=null;
  Console.WriteLine(checks+" controlled component assertions; no native keyboard/adapter/inference claim");return 0;
 }catch(Exception error){Console.Error.WriteLine(error);return 1;}finally{if(window!=null)window.ForceTestClose();}}
}
