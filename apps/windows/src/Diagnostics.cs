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
 static Rect SettingsWorkArea(Window owner){
  var host=System.Windows.PresentationSource.FromVisual(owner) as System.Windows.Interop.HwndSource;MaximizedBounds.MonitorInfo info;
  if(host!=null&&host.CompositionTarget!=null&&MaximizedBounds.TryGetMonitor(host.Handle,out info)){var t=host.CompositionTarget.TransformFromDevice;return new Rect(t.Transform(new Point(info.Work.Left,info.Work.Top)),t.Transform(new Point(info.Work.Right,info.Work.Bottom)));}
  return SystemParameters.WorkArea;
 }
 string FriendlyDeviceStatus(){
  if(gpuChecking)return "Checking availability...";
  if(GpuBackend!="cpu")return "Using "+selectedDeviceName+".";
  return processingMode=="gpu"?"Selected device is unavailable. Using the processor.":"Using the processor.";
 }
 void ShowProcessingSettings(){
  if(busy||preparingModels)return;
  var work=SettingsWorkArea(this);
  var dialog=new Window{Owner=this,Title="Settings",Width=Math.Max(1,Math.Min(480,work.Width-24)),MaxHeight=Math.Max(1,work.Height-24),MaxWidth=Math.Max(1,work.Width-24),SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
  var root=new DockPanel{Margin=new Thickness(20)};dialog.Content=root;
  var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,16,0,0)};DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
  var cancelButton=new Button{Content="Cancel",IsCancel=true,Padding=new Thickness(12,4,12,4)};
  var apply=new Button{Name="SaveProcessingSettings",Content="Save",IsDefault=true,Padding=new Thickness(12,4,12,4),Margin=new Thickness(8,0,0,0)};actions.Children.Add(cancelButton);actions.Children.Add(apply);cancelButton.Click+=delegate{dialog.Close();};
  var panel=new StackPanel();var scroll=new ScrollViewer{Name="SettingsBody",Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};root.Children.Add(scroll);
  Action<string> heading=label=>panel.Children.Add(new TextBlock{Text=label,FontSize=14,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,8)});
  heading("Processing");
  var adapterBox=new ComboBox{Name="ProcessingDevice",MinHeight=30,Margin=new Thickness(0,0,0,7)};panel.Children.Add(adapterBox);System.Windows.Automation.AutomationProperties.SetName(adapterBox,"Processing device");
  var automatic=new AdapterChoice{Id=-2,Name="Automatic"};var cpu=new AdapterChoice{Id=-1,Name="Processor (CPU)"};adapterBox.Items.Add(automatic);adapterBox.Items.Add(cpu);adapterBox.SelectedItem=GpuBackend=="cpu"&&!gpuChecking?cpu:automatic;adapterBox.ToolTip="You can leave this on Automatic.";
  var state=new TextBlock{Name="CurrentProcessingDevice",Text=FriendlyDeviceStatus(),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16)};panel.Children.Add(state);
  heading("Diagnostics");
  var collect=new CheckBox{Name="RecordDiagnostics",Content="Save diagnostic reports",IsChecked=diagnosticsEnabled,Margin=new Thickness(0,0,0,6)};panel.Children.Add(collect);
  panel.Children.Add(new TextBlock{Text="Optional. No images included. Nothing is sent automatically.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)});
  var export=new Button{Content="Export report...",Padding=new Thickness(10,4,10,4),HorizontalAlignment=HorizontalAlignment.Left};panel.Children.Add(export);
  var feedback=new TextBlock{TextWrapping=TextWrapping.Wrap};panel.Children.Add(feedback);
  var detailsPanel=new StackPanel{Margin=new Thickness(0,10,0,0)};
  var more=new Expander{Name="ProcessingDetails",Header="More options",IsExpanded=false,Content=detailsPanel,Margin=new Thickness(0,16,0,0)};panel.Children.Add(more);
  var retry=new CheckBox{Name="CpuRetry",Content="Retry on the processor if needed",ToolTip="Applies when graphics processing reports an error.",IsChecked=allowCpuRetry,Margin=new Thickness(0,0,0,10)};detailsPanel.Children.Add(retry);
  var hardware=new TextBlock{Text="Checking devices...",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};detailsPanel.Children.Add(hardware);
  var technical=new TextBlock{Name="ProcessingTechnicalDetails",Text=deviceStatus+"\nLast result: "+lastExecution,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};detailsPanel.Children.Add(technical);
  var folder=new Button{Content="Open report folder",Padding=new Thickness(10,4,10,4),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,8)};detailsPanel.Children.Add(folder);
  var modelsButton=new Button{Content="Manage models...",Padding=new Thickness(10,4,10,4),HorizontalAlignment=HorizontalAlignment.Left};detailsPanel.Children.Add(modelsButton);modelsButton.Click+=async delegate{dialog.Close();await OpenModels();};
  export.Click+=delegate{try{
   var picker=new SaveFileDialog{Title="Export report",Filter="Diagnostic ZIP|*.zip",DefaultExt=".zip",AddExtension=true,OverwritePrompt=false,FileName="NCF-Diagnostics-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".zip"};
   if(picker.ShowDialog(dialog)!=true)return;int count=ExportProcessingReports(picker.FileName);feedback.Margin=new Thickness(0,8,0,0);feedback.Text=count==0?"No reports yet. Enable reports before your next enhancement.":"Report saved. You can share it when you are ready.";
  }catch{feedback.Margin=new Thickness(0,8,0,0);feedback.Text="Could not save the report. Please choose another location or a new file name.";}};
  folder.Click+=delegate{try{Directory.CreateDirectory(ReportRoot);Process.Start(new ProcessStartInfo("explorer.exe",Quote(ReportRoot)){UseShellExecute=true});}catch{feedback.Text="Could not open the report folder.";}};
  apply.Click+=delegate{var choice=adapterBox.SelectedItem as AdapterChoice;if(choice==null)return;string error;if(!SaveProcessingChoice(choice,retry.IsChecked==true,collect.IsChecked==true,out error)){feedback.Text="Could not save settings. Please try again.";feedback.Margin=new Thickness(0,8,0,0);return;}dialog.Close();};
  bool dialogClosed=false;dialog.Closed+=delegate{dialogClosed=true;};dialog.Loaded+=async delegate{try{
   var rows=HardwareRows(await ReadHardware()).Where(row=>!Convert.ToBoolean(row["software"])).ToList();if(dialogClosed)return;
   foreach(var row in rows){int id=Convert.ToInt32(row["device_id"]);string name=Convert.ToString(row["device_name"]);bool duplicate=rows.Count(r=>Convert.ToString(r["device_name"])==name)>1;var choice=new AdapterChoice{Id=id,Name=name+(duplicate?" ("+(id+1)+")":""),Key=ProcessingPreferences.AdapterKey(row)};adapterBox.Items.Add(choice);if(id==selectedDeviceId&&GpuBackend!="cpu"){selectedDeviceName=name;if(processingMode=="gpu")adapterBox.SelectedItem=choice;}}
   state.Text=FriendlyDeviceStatus();technical.Text=deviceStatus+"\nLast result: "+lastExecution;
   hardware.Text=rows.Count==0?"No graphics card found.":String.Join("\n",rows.Select(row=>Convert.ToString(row["device_name"])+" (#"+row["device_id"]+") - "+(Convert.ToDouble(row["dedicated_bytes"])/1073741824).ToString("0.0")+" GiB dedicated memory"));
  }catch{if(!dialogClosed){state.Text=GpuBackend=="cpu"?"Using the processor.":"Using the current device.";hardware.Text="Device details are unavailable.";}}};
  ApplyDialogAppearance(dialog);root.Background=dialog.Background;retry.Foreground=appearance.Text;collect.Foreground=appearance.Text;more.Foreground=appearance.Text;
#if CLOSE_REGRESSION
  if(ProcessingSettingsCreatedOverride!=null)ProcessingSettingsCreatedOverride(dialog);
#endif
  dialog.ShowDialog();
 }
}
}
