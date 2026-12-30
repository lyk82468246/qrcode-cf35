using System;
using System.Collections.Generic;
using System.Globalization;

namespace QRCode
{
    /// <summary>
    /// 轻量运行时 i18n。两套词典，菜单可切换，选择持久化到 AppSettings。
    /// 借鉴自 lyk82468246/localsend-winforms 的 Backend/I18n.cs。
    /// </summary>
    public static class I18n
    {
        public const string LangEn = "en";
        public const string LangZh = "zh";

        private static string _current;
        private static readonly Dictionary<string, Dictionary<string, string>> _dicts
            = new Dictionary<string, Dictionary<string, string>>();

        public static event EventHandler LanguageChanged;

        static I18n()
        {
            Init();
            _current = DetectDefault();
        }

        public static string Current
        {
            get { return _current; }
            set
            {
                string v = (value == LangZh) ? LangZh : LangEn;
                if (v == _current) return;
                _current = v;
                EventHandler h = LanguageChanged;
                if (h != null) try { h(null, EventArgs.Empty); } catch { }
            }
        }

        public static string T(string key)
        {
            string v;
            Dictionary<string, string> d;
            if (_dicts.TryGetValue(_current, out d) && d.TryGetValue(key, out v)) return v;
            if (_dicts.TryGetValue(LangEn, out d) && d.TryGetValue(key, out v)) return v;
            return key;
        }

        public static string T(string key, object a)
        { return string.Format(CultureInfo.InvariantCulture, T(key), a); }

        public static string T(string key, object a, object b)
        { return string.Format(CultureInfo.InvariantCulture, T(key), a, b); }

        private static string DetectDefault()
        {
            try
            {
                string name = CultureInfo.CurrentCulture.Name;
                if (!string.IsNullOrEmpty(name) && name.ToLower().StartsWith("zh")) return LangZh;
            }
            catch { }
            return LangEn;
        }

        private static void Init()
        {
            Dictionary<string, string> en = new Dictionary<string, string>();
            Dictionary<string, string> zh = new Dictionary<string, string>();

            // window titles
            en["gen.title"] = "QR Tool - Generate";        zh["gen.title"] = "QR 工具 - 生成";
            en["dec.title"] = "QR Tool - Decode";          zh["dec.title"] = "QR 工具 - 解析";

            // menus (shared)
            en["menu.more"] = "Menu";                      zh["menu.more"] = "菜单";
            en["menu.exit"] = "Exit";                      zh["menu.exit"] = "退出";
            en["menu.language"] = "Language";              zh["menu.language"] = "语言";
            en["menu.lang.en"] = "English";                zh["menu.lang.en"] = "English";
            en["menu.lang.zh"] = "Chinese";                zh["menu.lang.zh"] = "中文";
            en["menu.about"] = "About...";                 zh["menu.about"] = "关于…";

            // about dialog
            en["about.body"] = "QR Tool for Windows Mobile 6 / .NET CF 3.5.\nGenerate and decode QR codes / 1D barcodes, with image and camera input.\n\nProject:";
            zh["about.body"] = "适用于 Windows Mobile 6 / .NET CF 3.5 的 QR 工具。\n支持生成与解析各类一维/二维码，可从图片或摄像头输入。\n\n项目地址：";
            en["about.openAsk"] = "Open the project page in your browser?";
            zh["about.openAsk"] = "在浏览器中打开项目主页？";

            // gen menus
            en["menu.gen.toDec"] = "Decode...";            zh["menu.gen.toDec"] = "解析…";
            en["menu.gen.saveImg"] = "Save Image";         zh["menu.gen.saveImg"] = "保存图片";
            en["menu.gen.generate"] = "Generate";          zh["menu.gen.generate"] = "生成";

            // dec menus
            en["menu.dec.toGen"] = "Generate...";          zh["menu.dec.toGen"] = "生成…";
            en["menu.dec.saveText"] = "Save Text";         zh["menu.dec.saveText"] = "保存文本";
            en["menu.dec.scan"] = "Scan";                  zh["menu.dec.scan"] = "扫码";

            // labels
            en["label.type"] = "Type:";                    zh["label.type"] = "类型:";
            en["label.file"] = "File:";                    zh["label.file"] = "文件:";
            en["label.fileNone"] = "File: (none)";         zh["label.fileNone"] = "文件: (未选择)";
            en["label.browse"] = "Browse";                 zh["label.browse"] = "浏览";
            en["label.detected"] = "Detected:";            zh["label.detected"] = "类型:";
            en["label.detectedFmt"] = "Detected: {0}";     zh["label.detectedFmt"] = "类型: {0}";
            en["label.fileFmt"] = "File: {0}";             zh["label.fileFmt"] = "文件: {0}";

            // format names (for combobox display)
            en["fmt.qr"] = "QR Code";                      zh["fmt.qr"] = "QR 码";
            en["fmt.datamatrix"] = "Data Matrix";          zh["fmt.datamatrix"] = "Data Matrix";
            en["fmt.aztec"] = "Aztec";                     zh["fmt.aztec"] = "Aztec";
            en["fmt.pdf417"] = "PDF417";                   zh["fmt.pdf417"] = "PDF417";
            en["fmt.code128"] = "Code 128";                zh["fmt.code128"] = "Code 128";
            en["fmt.code39"] = "Code 39";                  zh["fmt.code39"] = "Code 39";
            en["fmt.code93"] = "Code 93";                  zh["fmt.code93"] = "Code 93";
            en["fmt.codabar"] = "Codabar";                 zh["fmt.codabar"] = "Codabar";
            en["fmt.itf"] = "ITF";                         zh["fmt.itf"] = "ITF";
            en["fmt.ean13"] = "EAN-13";                    zh["fmt.ean13"] = "EAN-13";
            en["fmt.ean8"] = "EAN-8";                      zh["fmt.ean8"] = "EAN-8";
            en["fmt.upca"] = "UPC-A";                      zh["fmt.upca"] = "UPC-A";
            en["fmt.upce"] = "UPC-E";                      zh["fmt.upce"] = "UPC-E";
            en["fmt.unknown"] = "Unknown";                 zh["fmt.unknown"] = "未识别";

            // messages
            en["msg.tip"] = "Tip";                         zh["msg.tip"] = "提示";
            en["msg.error"] = "Error";                     zh["msg.error"] = "错误";
            en["msg.inputEmpty"] = "Please enter content"; zh["msg.inputEmpty"] = "请输入内容";
            en["msg.noImage"] = "No image generated";      zh["msg.noImage"] = "尚未生成图像";
            en["msg.noText"] = "No text to save";          zh["msg.noText"] = "没有可保存的文本";
            en["msg.noFile"] = "Please select an image";   zh["msg.noFile"] = "请先选择图片";
            en["msg.notRecognized"] = "No barcode found";  zh["msg.notRecognized"] = "未识别到条码";
            en["msg.savedAt"] = "Saved:\n{0}";              zh["msg.savedAt"] = "已保存:\n{0}";
            en["msg.genFailed"] = "Generate failed: {0}";  zh["msg.genFailed"] = "生成失败: {0}";
            en["msg.decFailed"] = "Decode failed: {0}";    zh["msg.decFailed"] = "解析失败: {0}";
            en["msg.saveFailed"] = "Save failed: {0}";     zh["msg.saveFailed"] = "保存失败: {0}";
            en["msg.diskFull"] = "Not enough free storage space to save file.";
            zh["msg.diskFull"] = "可用存储空间不足，无法保存文件。";
            en["msg.loadFailed"] = "Load failed: {0}";     zh["msg.loadFailed"] = "无法加载图片: {0}";
            en["msg.cameraUnavail"] = "Camera unavailable: {0}"; zh["msg.cameraUnavail"] = "摄像头不可用: {0}";
            en["msg.openUrlPrompt"] = "The decoded content looks like a URL:\n\n{0}\n\nOpen in browser?";
            zh["msg.openUrlPrompt"] = "解析结果像是一个链接：\n\n{0}\n\n在浏览器中打开？";
            en["msg.urlFallback"] = "Could not launch a browser. URL:";
            zh["msg.urlFallback"] = "无法启动浏览器，请手动打开此地址：";

            // built-in file picker (commdlg.dll fallback)
            en["picker.title"] = "Select Image";           zh["picker.title"] = "选择图片";
            en["picker.open"] = "Open";                    zh["picker.open"] = "打开";
            en["picker.up"] = "Up";                        zh["picker.up"] = "上级";
            en["picker.cancel"] = "Cancel";                zh["picker.cancel"] = "取消";
            en["picker.allFiles"] = "Show all files";      zh["picker.allFiles"] = "显示所有文件";

            // file dialog filter (single-pattern; 多段过滤器在某些 WinForms/Common-Dialog 组合下卡死，
            // 与 LocalSend 对齐使用单段 *.*。)
            en["filter.images"] = "All files|*.*";
            zh["filter.images"] = "所有文件|*.*";

            _dicts[LangEn] = en;
            _dicts[LangZh] = zh;
        }
    }
}
