using System;
using System.IO;
using System.Reflection;

namespace QRCode
{
    internal static class AppPaths
    {
        // 取一个"在当前平台合适的"输出目录：
        //   PC: C:\Users\<user>\Documents\QRCode
        //   WM: \My Documents\QRCode
        // 同一份代码，无平台判断 —— 借鉴自 lyk82468246/localsend-winforms 的 Log/AppSettings 思路。
        public static string GetOutputDir()
        {
            string baseDir = null;
            try
            {
                string personal = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
                if (!string.IsNullOrEmpty(personal)) baseDir = personal;
            }
            catch { }
            if (baseDir == null)
            {
                // 兜底：exe 同目录
                try
                {
                    string codeBase = Assembly.GetExecutingAssembly().GetName().CodeBase;
                    if (!string.IsNullOrEmpty(codeBase))
                    {
                        if (codeBase.StartsWith("file:///")) codeBase = codeBase.Substring(8);
                        string exeDir = Path.GetDirectoryName(codeBase);
                        if (!string.IsNullOrEmpty(exeDir)) baseDir = exeDir;
                    }
                }
                catch { }
            }
            if (baseDir == null) baseDir = "\\";

            string dir = Path.Combine(baseDir, "QRCode");
            try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); } catch { }
            return dir;
        }

        public static string TimestampedName(string prefix, string ext)
        {
            return prefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "." + ext;
        }
    }
}
