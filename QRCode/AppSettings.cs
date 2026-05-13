using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace QRCode
{
    /// <summary>
    /// 持久化配置：JSON 文件，写入 &lt;Personal&gt;\QRCode\config.json
    /// 借鉴自 lyk82468246/localsend-winforms 的 Backend/AppSettings.cs。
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

        public static AppSettings LoadOrCreate()
        {
            string dir = AppPaths.GetOutputDir();
            string path = Path.Combine(dir, "config.json");

            AppSettings s = new AppSettings();
            s._path = path;
            s.GenHistory = new List<string>();
            s.DecHistory = new List<string>();

            if (File.Exists(path))
            {
                try
                {
                    string text;
                    using (StreamReader r = new StreamReader(path, Encoding.UTF8)) text = r.ReadToEnd();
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
                }
                catch { /* 损坏的 config 不要拖死启动 */ }
            }

            Current = s;
            return s;
        }

        public void Save()
        {
            try
            {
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
                using (StreamWriter w = new StreamWriter(_path, false, Encoding.UTF8))
                    w.Write(Json.Stringify(o));
            }
            catch { /* 配置写不进去也别影响主流程 */ }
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
