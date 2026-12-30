using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace QRCode
{
    /// <summary>
    /// 持久化配置：JSON 文件，写入 &lt;Personal&gt;\QRCode\config.json
    /// 支持原子落盘（.tmp -> .bak -> 替换）与损坏自动回退恢复。
    /// </summary>
    public sealed class AppSettings
    {
        // 语言
        public string Language;

        // 上次激活的窗体: "gen" 或 "dec"
        public string LastForm;

        // 生成侧的最近状态
        public string LastInputText;
        public string LastFormat;       // BarcodeFormat 枚举名

        // 解析侧的最近状态
        public string LastFilePath;
        public string LastDecodedText;
        public string LastDecodedFormat;

        // 历史记录占位（结构留接口，UI 暂未实现）
        public List<string> GenHistory;
        public List<string> DecHistory;

        private string _path;

        public static AppSettings Current { get; private set; }

        public string FilePath { get { return _path; } }

        public static AppSettings LoadOrCreate()
        {
            return LoadOrCreate(null);
        }

        public static AppSettings LoadOrCreate(string customPath)
        {
            string path = string.IsNullOrEmpty(customPath)
                ? Path.Combine(AppPaths.GetOutputDir(), "config.json")
                : customPath;

            AppSettings s = new AppSettings();
            s._path = path;
            s.GenHistory = new List<string>();
            s.DecHistory = new List<string>();

            string[] candidates = StorageGuard.GetRecoveryCandidates(path);
            for (int i = 0; i < candidates.Length; i++)
            {
                string cand = candidates[i];
                if (!File.Exists(cand)) continue;
                try
                {
                    string text;
                    using (StreamReader r = new StreamReader(cand, Encoding.UTF8))
                        text = r.ReadToEnd();
                    Dictionary<string, object> o = Json.ParseObject(text);
                    s.Language          = JsonHelpers.AsString(o, "language");
                    s.LastForm          = JsonHelpers.AsString(o, "lastForm");
                    s.LastInputText     = JsonHelpers.AsString(o, "lastInputText");
                    s.LastFormat        = JsonHelpers.AsString(o, "lastFormat");
                    s.LastFilePath      = JsonHelpers.AsString(o, "lastFilePath");
                    s.LastDecodedText   = JsonHelpers.AsString(o, "lastDecodedText");
                    s.LastDecodedFormat = JsonHelpers.AsString(o, "lastDecodedFormat");
                    LoadStringList(o, "genHistory", s.GenHistory);
                    LoadStringList(o, "decHistory", s.DecHistory);
                    if (i > 0)
                        DiagLog.Warn("AppSettings recovered from backup: " + cand);
                    break;
                }
                catch (Exception ex)
                {
                    DiagLog.Error("AppSettings parse failed for " + cand, ex);
                }
            }

            Current = s;
            return s;
        }

        public void Save()
        {
            try
            {
                if (!StorageGuard.HasEnoughSpace(_path, StorageGuard.MinConfigFreeBytes))
                {
                    DiagLog.Warn("AppSettings.Save skipped: low disk space for " + _path);
                    return;
                }
                Dictionary<string, object> o = new Dictionary<string, object>();
                o["language"]          = Language;
                o["lastForm"]          = LastForm;
                o["lastInputText"]     = LastInputText;
                o["lastFormat"]        = LastFormat;
                o["lastFilePath"]      = LastFilePath;
                o["lastDecodedText"]   = LastDecodedText;
                o["lastDecodedFormat"] = LastDecodedFormat;
                if (GenHistory != null) o["genHistory"] = ToObjectList(GenHistory);
                if (DecHistory != null) o["decHistory"] = ToObjectList(DecHistory);
                StorageGuard.WriteAllTextAtomic(_path, Json.Stringify(o));
            }
            catch (Exception ex)
            {
                DiagLog.Error("AppSettings.Save", ex);
            }
        }

        private static void LoadStringList(Dictionary<string, object> o, string key, List<string> target)
        {
            if (target == null || o == null || !o.ContainsKey(key)) return;
            List<object> arr = o[key] as List<object>;
            if (arr == null) return;
            target.Clear();
            for (int i = 0; i < arr.Count; i++)
            {
                if (arr[i] != null) target.Add(arr[i].ToString());
            }
        }

        private static List<object> ToObjectList(List<string> src)
        {
            List<object> r = new List<object>(src.Count);
            for (int i = 0; i < src.Count; i++) r.Add(src[i]);
            return r;
        }
    }
}
