using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
namespace NCF {
public sealed class ProcessingOptions {
 public string DeviceMode="auto",DeviceKey="";public bool AllowCpuRetry=true,Diagnostics=false;
}
public static class ProcessingPreferences {
 static readonly object gate=new object();
 static string PreferencePath{get{
#if CLOSE_REGRESSION
 if(TemporarySession.RegressionRoot!=null)return Path.Combine(TemporarySession.RegressionRoot,"processing.preferences");
#endif
 return Path.Combine(AppPaths.DataRoot,"processing.preferences");}}
 public static ProcessingOptions Read(){lock(gate){try{var file=new FileInfo(PreferencePath);if(!file.Exists||file.Length>8192)return new ProcessingOptions();var options=new JavaScriptSerializer().Deserialize<ProcessingOptions>(File.ReadAllText(PreferencePath,Encoding.UTF8));return Valid(options)?options:new ProcessingOptions();}catch{return new ProcessingOptions();}}}
 static bool Valid(ProcessingOptions o){return o!=null&&(o.DeviceMode=="auto"||o.DeviceMode=="cpu"||o.DeviceMode=="gpu")&&o.DeviceKey!=null&&o.DeviceKey.Length<=512&&(o.DeviceMode!="gpu"||o.DeviceKey.Length>0);}
 public static bool TrySave(ProcessingOptions options,out string error){error=null;if(!Valid(options)){error="Invalid processing settings.";return false;}lock(gate){string temp=null;try{string path=PreferencePath;Directory.CreateDirectory(Path.GetDirectoryName(path));temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllText(temp,new JavaScriptSerializer().Serialize(options),new UTF8Encoding(false));if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);return true;}catch(Exception e){error=e.Message;return false;}finally{if(temp!=null)try{File.Delete(temp);}catch{}}}}
 public static string AdapterKey(Dictionary<string,object> row){return Convert.ToString(row["vendor_id"],System.Globalization.CultureInfo.InvariantCulture)+":"+Convert.ToString(row["hardware_id"],System.Globalization.CultureInfo.InvariantCulture)+":"+Convert.ToString(row["device_name"]);}
 public static int ResolveAdapter(string key,IEnumerable<Dictionary<string,object>> rows){var found=rows.Where(r=>!Convert.ToBoolean(r["software"])&&AdapterKey(r)==key).ToArray();return found.Length==1?Convert.ToInt32(found[0]["device_id"]):-1;}
}
}
