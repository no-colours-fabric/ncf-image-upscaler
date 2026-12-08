using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace NCF {
public sealed partial class MainWindow {
#if CLOSE_REGRESSION
 public Func<Task<Dictionary<string,object>>> HardwareInventoryOverride;
 public Action<Window> ProcessingSettingsCreatedOverride;
#endif
 readonly Button settingsButton=new Button();
 static string ReportRoot {get{return Path.Combine(AppPaths.DataRoot,"diagnostics");}}
 static string LegacyReportRoot {get{
#if CLOSE_REGRESSION
  if(TemporarySession.RegressionRoot!=null)return Path.Combine(TemporarySession.RegressionRoot,"legacy-reports");
#endif
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NCF Image Upscaler Diagnostics","diagnostics");}}
 static int ExportProcessingReports(string destination){return DiagnosticAttempt.Export(new[]{ReportRoot,LegacyReportRoot},destination);}
 DiagnosticAttempt activeReport;
 bool diagnosticsEnabled,restoreAdapterChoice=true;
 string processingMode="auto",savedDeviceKey="",selectedDeviceName="Default graphics card",deviceStatus="Checking graphics card…",lastExecution="No image processed in this window yet.";
 sealed class AdapterChoice {public int Id;public string Name,Key;public override string ToString(){return Name;}}
 void InitializeProcessingPreferences(){var options=ProcessingPreferences.Read();processingMode=options.DeviceMode;savedDeviceKey=options.DeviceKey;allowCpuRetry=options.AllowCpuRetry;diagnosticsEnabled=options.Diagnostics;}
 void SaveProcessingPreferences(){string error;if(!ProcessingPreferences.TrySave(new ProcessingOptions{DeviceMode=processingMode,DeviceKey=savedDeviceKey,AllowCpuRetry=allowCpuRetry,Diagnostics=diagnosticsEnabled},out error))ShowError("Could not save processing settings.\n"+error);}
 static List<Dictionary<string,object>> HardwareRows(Dictionary<string,object> data){var list=data.ContainsKey("adapters")?data["adapters"] as IEnumerable:null;var rows=new List<Dictionary<string,object>>();if(list!=null)foreach(var item in list){var row=item as Dictionary<string,object>;if(row!=null)rows.Add(row);}return rows;}
 async Task<Dictionary<string,object>> ReadHardware(){
#if CLOSE_REGRESSION
  if(HardwareInventoryOverride!=null)return await HardwareInventoryOverride();
#endif
  return await Task.Factory.StartNew(()=>{
   var info=new ProcessStartInfo(Path.Combine(bundle,"runtime","python.exe"),Quote(Path.Combine(bundle,"engine","gpu_devices.py"))){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=bundle,RedirectStandardOutput=true,RedirectStandardError=true};info.EnvironmentVariables["PYTHONDONTWRITEBYTECODE"]="1";
   using(var p=Process.Start(info)){var output=Task.Factory.StartNew(()=>p.StandardOutput.ReadToEnd());var errors=Task.Factory.StartNew(()=>p.StandardError.ReadToEnd());if(!p.WaitForExit(5000)){p.Kill();p.WaitForExit();throw new IOException("Could not read graphics cards. You can still use the CPU.");}return new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(output.Result.Trim());}
  });
 }
 static string DescribeExecution(Dictionary<string,object> data){string backend=data.ContainsKey("backend")?Convert.ToString(data["backend"]):"";if(backend.IndexOf("unverified",StringComparison.OrdinalIgnoreCase)>=0)return "Execution device could not be verified.";bool fallback=data.ContainsKey("fallback_reason")&&!String.IsNullOrEmpty(Convert.ToString(data["fallback_reason"]));if(fallback)return "CPU — used after a GPU error or unavailable GPU";if(backend.StartsWith("GPU"))return "GPU — DirectML"+(backend.Contains("CPU nodes")?" (with some CPU operations)":"");return backend=="CPU"?"CPU — processor":"Execution device not yet verified";}
 bool SaveProcessingChoice(AdapterChoice choice,bool retry,bool diagnostics,out string error){
  error=null;if(busy||preparingModels||windowClosed){error="Wait for processing to finish before changing settings.";return false;}
  var options=new ProcessingOptions{DeviceMode=choice.Id==-1?"cpu":choice.Id==-2?"auto":"gpu",DeviceKey=choice.Id>=0?choice.Key??"":"",AllowCpuRetry=retry,Diagnostics=diagnostics};
  if(!ProcessingPreferences.TrySave(options,out error))return false;
  processingMode=options.DeviceMode;savedDeviceKey=options.DeviceKey;allowCpuRetry=retry;diagnosticsEnabled=diagnostics;restoreAdapterChoice=false;
  selectedDeviceName=choice.Id==-2?"Default graphics card":choice.Name;
  SelectDiagnosticAdapter(choice.Id==-2?0:choice.Id,retry);return true;
 }
 void ShowProcessingSettings(){
  if(busy||preparingModels)return;
  var dialog=new Window{Owner=this,Title="Settings",Width=590,MaxHeight=Math.Max(320,SystemParameters.WorkArea.Height-30),SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
  var panel=new StackPanel{Margin=new Thickness(22)};dialog.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  Action<string> heading=s=>panel.Children.Add(new TextBlock{Text=s,FontSize=15,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,4,0,10)});
  Action<string> text=s=>panel.Children.Add(new TextBlock{Text=s,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)});
  heading("Image processing");text("Choose which device enhances your images. Processing stays on your computer.");
  var adapterBox=new ComboBox{Name="ProcessingDevice",MinHeight=30,Margin=new Thickness(0,0,0,8)};panel.Children.Add(adapterBox);System.Windows.Automation.AutomationProperties.SetName(adapterBox,"Processing device");
  var automatic=new AdapterChoice{Id=-2,Name="Automatic — default graphics card"};var cpu=new AdapterChoice{Id=-1,Name="CPU — processor only"};adapterBox.Items.Add(automatic);adapterBox.Items.Add(cpu);adapterBox.SelectedItem=GpuBackend=="cpu"&&!gpuChecking?cpu:automatic;
  var hardware=new TextBlock{Text="Reading available graphics cards…",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};panel.Children.Add(hardware);
  var state=new TextBlock{Text=(gpuChecking?"Checking device…":GpuBackend=="cpu"?"Current device: CPU":"Current device: "+selectedDeviceName)+"\n"+deviceStatus+"\nLast result: "+lastExecution,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};panel.Children.Add(state);
  var retry=new CheckBox{Name="CpuRetry",Content="Try the CPU if GPU processing reports an error",IsChecked=allowCpuRetry,Margin=new Thickness(0,0,0,8)};panel.Children.Add(retry);
  text("The graphics card may still use the CPU for some operations. Automatic uses the default display adapter, which may not be the fastest. A device check confirms availability, not image quality. If a result looks wrong, select CPU and try again.");
  heading("Diagnostics");var collect=new CheckBox{Name="RecordDiagnostics",Content="Record diagnostic reports",IsChecked=diagnosticsEnabled,Margin=new Thickness(0,0,0,8)};panel.Children.Add(collect);
  text("Off by default. When enabled, future attempts record device, memory, timing and numeric image statistics, including errors and cancellation. Images, original file names/paths and raw runtime logs are excluded from exported reports. Nothing is uploaded. Turning this off stops new reports; existing reports remain available. Export also includes reports from the earlier Diagnostics app.");
  var reportActions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,12)};panel.Children.Add(reportActions);var export=new Button{Content="Export report…",Padding=new Thickness(10,4,10,4)};reportActions.Children.Add(export);var folder=new Button{Content="Open report folder",Padding=new Thickness(10,4,10,4),Margin=new Thickness(8,0,0,0)};reportActions.Children.Add(folder);
  var feedback=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};panel.Children.Add(feedback);
  export.Click+=delegate{try{Directory.CreateDirectory(ReportRoot);var picker=new SaveFileDialog{Title="Export diagnostic report — choose a new file",Filter="Diagnostic ZIP|*.zip",DefaultExt=".zip",AddExtension=true,OverwritePrompt=false,FileName="NCF-Diagnostics-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".zip"};if(picker.ShowDialog(dialog)!=true)return;int count=ExportProcessingReports(picker.FileName);feedback.Text="Exported "+count+" attempts. The ZIP stays local until you send it.";}catch(Exception e){feedback.Text="Could not export: "+e.Message;}};
  folder.Click+=delegate{try{Directory.CreateDirectory(ReportRoot);Process.Start(new ProcessStartInfo("explorer.exe",Quote(ReportRoot)){UseShellExecute=true});}catch(Exception e){feedback.Text=e.Message;}};
  heading("Models");text("Verified models are reused. Missing models are prepared before enhancement; image processing itself does not download.");var modelsButton=new Button{Content="Manage models…",Padding=new Thickness(10,4,10,4),HorizontalAlignment=HorizontalAlignment.Left};panel.Children.Add(modelsButton);
  modelsButton.Click+=async delegate{dialog.Close();await OpenModels();};
  var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};panel.Children.Add(actions);
  var cancelButton=new Button{Content="Cancel",IsCancel=true,Padding=new Thickness(12,4,12,4)};var apply=new Button{Name="SaveProcessingSettings",Content="Save settings",IsDefault=true,Padding=new Thickness(12,4,12,4),Margin=new Thickness(8,0,0,0)};actions.Children.Add(cancelButton);actions.Children.Add(apply);cancelButton.Click+=delegate{dialog.Close();};
  apply.Click+=delegate{var choice=adapterBox.SelectedItem as AdapterChoice;if(choice==null)return;string error;if(!SaveProcessingChoice(choice,retry.IsChecked==true,collect.IsChecked==true,out error)){feedback.Text=error;return;}dialog.Close();};
  bool dialogClosed=false;dialog.Closed+=delegate{dialogClosed=true;};dialog.Loaded+=async delegate{try{var data=await ReadHardware();if(dialogClosed)return;var rows=HardwareRows(data).Where(row=>!Convert.ToBoolean(row["software"])).ToList();foreach(var row in rows){int id=Convert.ToInt32(row["device_id"]);string name=Convert.ToString(row["device_name"]);var choice=new AdapterChoice{Id=id,Name=name+" — GPU #"+id,Key=ProcessingPreferences.AdapterKey(row)};adapterBox.Items.Add(choice);if(id==selectedDeviceId&&GpuBackend!="cpu"){selectedDeviceName=name;if(processingMode=="gpu")adapterBox.SelectedItem=choice;}}
   state.Text=(gpuChecking?"Checking device?":GpuBackend=="cpu"?"Current device: CPU":"Current device: "+selectedDeviceName)+"\n"+deviceStatus+"\nLast result: "+lastExecution;
   hardware.Text=rows.Count==0?"No hardware GPU found. CPU processing is available.":String.Join("\n",rows.Select(row=>Convert.ToString(row["device_name"])+" · "+(Convert.ToDouble(row["dedicated_bytes"])/1073741824).ToString("0.0")+" GB dedicated memory"));
  }catch(Exception e){if(!dialogClosed)hardware.Text=e.Message;}};
  ApplyDialogAppearance(dialog);((Control)dialog.Content).Background=dialog.Background;retry.Foreground=appearance.Text;collect.Foreground=appearance.Text;
#if CLOSE_REGRESSION
  if(ProcessingSettingsCreatedOverride!=null)ProcessingSettingsCreatedOverride(dialog);
#endif
  dialog.ShowDialog();
 }
}
}
