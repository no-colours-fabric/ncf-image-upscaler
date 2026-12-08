using System;
using System.IO;
namespace NCF {
public static class AppPaths {
 public const string ProductName="NCF Image Upscaler";
 public static string DataRoot {get{
#if CLOSE_REGRESSION
 if(!String.IsNullOrEmpty(TemporarySession.RegressionRoot))return Path.Combine(TemporarySession.RegressionRoot,"processing-data");
#endif
 return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),ProductName);}}
}
}
