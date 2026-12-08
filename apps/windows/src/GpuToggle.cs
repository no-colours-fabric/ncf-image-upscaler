using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls.Primitives;
namespace NCF {
public sealed partial class MainWindow {
 readonly ToggleButton gpuToggle=new ToggleButton();
 bool gpuAvailable,gpuChecking=true;
 int selectedDeviceId,probeGeneration;bool allowCpuRetry=true;
 string GpuBackend {get{return gpuAvailable&&gpuToggle.IsChecked==true?"auto":"cpu";}}
 void InitializeGpuToggle(){gpuToggle.Width=74;gpuToggle.Height=24;gpuToggle.Margin=new Thickness(0,0,6,0);gpuToggle.Visibility=Visibility.Collapsed;gpuToggle.Click+=delegate{UpdateGpuToggle();processingMode=gpuToggle.IsChecked==true?(String.IsNullOrEmpty(savedDeviceKey)?"auto":"gpu"):"cpu";deviceStatus=gpuToggle.IsChecked==true?"GPU is available: "+selectedDeviceName+" (#"+selectedDeviceId+")":"CPU is selected. GPU processing is turned off.";SaveProcessingPreferences();Refresh();};UpdateGpuToggle();}
 void SetGpuAvailable(bool available){gpuAvailable=available;gpuChecking=false;gpuToggle.Visibility=available?Visibility.Visible:Visibility.Collapsed;gpuToggle.IsChecked=available;UpdateGpuToggle();}
 void UpdateGpuToggle(){bool on=gpuAvailable&&gpuToggle.IsChecked==true;gpuToggle.Content=on?"GPU On":"GPU Off";StyleGpuToggle();gpuToggle.ToolTip=on?"Use DirectML adapter #"+selectedDeviceId+(allowCpuRetry?", with CPU retry after GPU errors":"; CPU retry disabled"):"Use CPU";System.Windows.Automation.AutomationProperties.SetName(gpuToggle,Convert.ToString(gpuToggle.Content));}
 readonly object gpuProbeGate=new object();Process gpuProbeProcess;bool gpuProbeStopped;
#if CLOSE_REGRESSION
 public Func<Task<bool>> GpuCapabilityOverride;
#endif
 void StopGpuProbe(){lock(gpuProbeGate){gpuProbeStopped=true;probeGeneration++;KillGpuProbe();}}
 void KillGpuProbe(){if(gpuProbeProcess!=null)try{if(!gpuProbeProcess.HasExited)gpuProbeProcess.Kill();}catch{}}
 void SelectDiagnosticAdapter(int id,bool retry){
  if(busy||preparingModels||windowClosed)return;allowCpuRetry=retry;
  lock(gpuProbeGate){probeGeneration++;KillGpuProbe();}
  if(id<0){deviceStatus="CPU is selected. GPU processing is turned off.";gpuChecking=false;gpuToggle.IsChecked=false;UpdateGpuToggle();Refresh();return;}
  selectedDeviceId=id;gpuChecking=true;gpuAvailable=false;gpuToggle.Visibility=Visibility.Collapsed;Refresh();BeginGpuDetection();
 }
 async void BeginGpuDetection(){int generation=probeGeneration;try{
  if(restoreAdapterChoice&&!String.IsNullOrEmpty(savedDeviceKey)){
   var inventory=await ReadHardware();if(windowClosed||generation!=probeGeneration)return;
   var choices=HardwareRows(inventory);int resolved=ProcessingPreferences.ResolveAdapter(savedDeviceKey,choices);
   if(resolved<0){SetGpuAvailable(false);deviceStatus="Saved graphics card is unavailable or ambiguous. CPU is active; choose a device in Settings.";Refresh();status.Text=deviceStatus;return;}
   selectedDeviceId=resolved;selectedDeviceName=Convert.ToString(choices.Find(row=>Convert.ToInt32(row["device_id"])==resolved)["device_name"]);
  }
  restoreAdapterChoice=false;await DetectGpu();
 }catch{if(!windowClosed&&generation==probeGeneration){SetGpuAvailable(false);deviceStatus="GPU check failed. CPU is active; open Settings to retry.";Refresh();}}}
 static System.Collections.Generic.Dictionary<string,object> ParseGpuProbeOutput(string output){return new JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(output.Split('\n').Reverse().First(line=>line.TrimStart().StartsWith("{")));}
 async Task DetectGpu(){
  int generation=probeGeneration,device=selectedDeviceId;bool recordDiagnostics=diagnosticsEnabled;bool available;
#if CLOSE_REGRESSION
  if(GpuCapabilityOverride!=null)available=await GpuCapabilityOverride();else
#endif
  available=await Task.Factory.StartNew(()=>{
   var info=new ProcessStartInfo(Path.Combine(bundle,"runtime","python.exe"),Quote(Path.Combine(bundle,"engine","gpu_capability.py"))+" "+Quote(session)+" "+device){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=bundle};info.EnvironmentVariables["PYTHONDONTWRITEBYTECODE"]="1";
   DiagnosticAttempt report=null;
   try{if(recordDiagnostics)report=new DiagnosticAttempt(ReportRoot,"","","capability",1,"auto",device,false,bundle);}catch{}
   try{using(var process=new Process{StartInfo=info}){try{
    lock(gpuProbeGate){if(gpuProbeStopped||generation!=probeGeneration)return false;process.Start();gpuProbeProcess=process;}
    var output=Task.Factory.StartNew(()=>process.StandardOutput.ReadToEnd());var errors=Task.Factory.StartNew(()=>process.StandardError.ReadToEnd());
    if(!process.WaitForExit(15000)){process.Kill();process.WaitForExit();return false;}
    var data=ParseGpuProbeOutput(output.Result);if(report!=null){data["event"]="capability_result";data["exit_code"]=process.ExitCode;report.Record(data);}return process.ExitCode==0&&data.ContainsKey("available")&&Convert.ToBoolean(data["available"]);
   }finally{lock(gpuProbeGate){if(gpuProbeProcess==process)gpuProbeProcess=null;}}}}catch(Exception error){if(report!=null)report.Failure(error);return false;}finally{if(report!=null)report.Dispose();}
  });
  if(windowClosed||generation!=probeGeneration)return;SetGpuAvailable(available);if(processingMode=="cpu"){gpuToggle.IsChecked=false;UpdateGpuToggle();deviceStatus="CPU is selected. "+(available?"GPU is available if you turn it on.":"No compatible GPU was verified.");}else deviceStatus=available?"GPU is available: "+selectedDeviceName+" (#"+device+")":"GPU check failed. CPU is active; open Settings to choose another device.";Refresh();if(!available)status.Text=deviceStatus;
 }
}
}
