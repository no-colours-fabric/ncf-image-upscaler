using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using NCF;
class DiagnosticBridgeSmoke {
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;static int checks;
 static void Check(bool condition,string name){if(!condition)throw new Exception(name);checks++;Console.WriteLine("PASS "+name);}
 static void Set(object o,string name,object value){o.GetType().GetField(name,flags).SetValue(o,value);}
 static void Pump(){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
 [STAThread]static int Main(string[] args){MainWindow w=null;try{
  string root=Path.GetFullPath(args[0]),bundle=Path.GetFullPath(args[1]),models=Path.GetFullPath(args[2]),source=Path.GetFullPath(args[3]);Directory.CreateDirectory(root);TemporarySession.RegressionRoot=Path.Combine(root,"sessions");Directory.CreateDirectory(TemporarySession.RegressionRoot);var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());w=new MainWindow(null);Set(w,"bundle",bundle);
  foreach(string name in new[]{"cpu","error","cancel"}){
   string output=Path.Combine(root,name+".png");using(var report=new DiagnosticAttempt(Path.Combine(root,"reports"),source,output,"fast",1,name=="cpu"?"cpu":"auto",name=="error"?99:0,false,bundle)){
    Set(w,"activeReport",report);Set(w,"cancelRequested",false);Set(w,"busy",true);
    var arguments=new[]{"--input",source,"--output",output,"--model","fast","--scale","1","--backend",name=="cpu"?"cpu":"auto","--device-id",name=="error"?"99":"0","--no-cpu-retry","--diagnostics","--model-root",models};
    var method=typeof(MainWindow).GetMethod("RunWorker",flags);var task=Task.Factory.StartNew(()=>method.Invoke(w,new object[]{arguments}));bool requested=false;var watch=System.Diagnostics.Stopwatch.StartNew();
    while(!task.IsCompleted&&watch.Elapsed.TotalSeconds<120){Pump();if(name=="cancel"&&!requested){var process=typeof(MainWindow).GetField("worker",flags).GetValue(w) as System.Diagnostics.Process;try{if(process!=null&&process.Id>0){typeof(MainWindow).GetMethod("CancelWorker",flags).Invoke(w,null);requested=true;}}catch{}}}
    Check(task.IsCompleted,name+" bounded real parent-worker bridge exits");var outcome=task.GetAwaiter().GetResult();var fields=outcome.GetType();object completed=fields.GetField("Completed").GetValue(outcome);bool cancelled=(bool)fields.GetField("Cancelled").GetValue(outcome);string error=fields.GetField("Error").GetValue(outcome) as string;
    Check(name=="cpu"?completed!=null&&File.Exists(output):name=="cancel"?cancelled&&!File.Exists(output):error!=null&&!File.Exists(output),name+" correct outcome and file publication");Set(w,"worker",null);Set(w,"busy",false);Set(w,"activeReport",null);
   }
  }
  Check(DiagnosticAttempt.Export(Path.Combine(root,"reports"),Path.Combine(root,"actual-bridge.zip"))==3,"Success/error/cancel survive and export as three attempts");
  var all=String.Join("\n",Array.ConvertAll(Directory.GetFiles(Path.Combine(root,"reports")),File.ReadAllText));Check(all.Contains("launcher_exit")&&all.Contains("guard_exit")&&all.Contains("tile_written"),"UI bridge persists real tile/guard/process events");Check(all.Contains("exe_sha256")&&all.Contains("build_identity"),"Final bundle identity included");Check(!all.Contains(source)&&!all.Contains(Path.GetFileName(source))&&!all.Contains(Environment.MachineName),"Actual parent reports exclude source identity and hostname");Console.WriteLine(checks+" bridge assertions; real small worker/process/ZIP, not native desktop input");return 0;
 }catch(Exception error){Console.Error.WriteLine(error);return 1;}finally{if(w!=null)w.ForceTestClose();}}
}
