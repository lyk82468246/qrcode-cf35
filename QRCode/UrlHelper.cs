using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace QRCode
{
    /// <summary>
    /// 浏览器拉起、URL 判断、"关于"弹窗共用工具。
    /// CF 3.5 没有"传 URL 自动调浏览器"的 ShellExecute 模式，
    /// 这里按顺序试几个常见可执行文件名 + PC 兜底。
    /// </summary>
    public static class UrlHelper
    {
        public const string ProjectUrl = "https://github.com/lyk82468246/qrcode-cf35";

        // 顶级域白名单：用来识别那些省略了协议头的链接（如 "example.com/foo"）。
        // 不追求覆盖 ICANN 全表（那是上千条），只列日常常见的；漏判时用户仍能从结果框手动复制。
        private static readonly string[] _commonTlds = new string[] {
            // 通用顶级域
            "com", "net", "org", "edu", "gov", "mil", "int",
            "info", "biz", "name", "pro",
            // 常见新 gTLD
            "io", "ai", "app", "dev", "co", "me", "tv", "cc",
            "xyz", "top", "tech", "blog", "online", "site", "store", "club", "vip",
            // 常见国别
            "cn", "us", "uk", "de", "jp", "fr", "ru", "br", "in", "au", "ca",
            "kr", "hk", "tw", "sg", "eu", "it", "es", "nl", "se", "no", "ch",
            "pl", "tr", "mx", "za", "id", "ph", "th", "vn", "be", "at", "dk",
            "fi", "ie", "pt", "gr", "il", "ae", "sa", "ar", "cl", "nz", "my"
        };

        /// <summary>
        /// 判断一段文本是否"整体看起来就是一个 URL"。
        /// 多词文本（含空白）一律视为非 URL，避免误判普通短句。
        /// </summary>
        public static bool LooksLikeUrl(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            string t = s.Trim();
            if (t.Length < 4) return false;

            // 含任何空白说明不是单一 URL，是带 URL 的一段文本——不主动跳转
            for (int i = 0; i < t.Length; i++)
            {
                char c = t[i];
                if (c == ' ' || c == '\t' || c == '\n' || c == '\r') return false;
            }

            string lower = t.ToLower();
            if (lower.StartsWith("http://") || lower.StartsWith("https://") || lower.StartsWith("ftp://"))
                return true;
            // "www." 开头，且 www. 之后还得有一个点（保证不是 "www.x"）
            if (lower.StartsWith("www.") && lower.IndexOf('.', 4) > 4) return true;

            return LooksLikeHostWithTld(lower);
        }

        /// <summary>
        /// 对无协议头的字符串做 host.tld 形态判断：
        /// 切到第一个 '/'、'?'、'#' 前作为 host，取最后一段当 TLD，
        /// 必须是字母、长度 2~6、且命中白名单。
        /// </summary>
        private static bool LooksLikeHostWithTld(string lower)
        {
            int hostEnd = lower.Length;
            for (int i = 0; i < lower.Length; i++)
            {
                char c = lower[i];
                if (c == '/' || c == '?' || c == '#') { hostEnd = i; break; }
            }
            string host = lower.Substring(0, hostEnd);

            // 去掉可能的端口号
            int colon = host.IndexOf(':');
            if (colon >= 0) host = host.Substring(0, colon);

            int dot = host.LastIndexOf('.');
            if (dot <= 0 || dot >= host.Length - 1) return false;

            string tld = host.Substring(dot + 1);
            if (tld.Length < 2 || tld.Length > 6) return false;
            for (int i = 0; i < tld.Length; i++)
            {
                char c = tld[i];
                if (!(c >= 'a' && c <= 'z')) return false;
            }

            for (int i = 0; i < _commonTlds.Length; i++)
            {
                if (_commonTlds[i] == tld) return true;
            }
            return false;
        }

        /// <summary>缺协议头时补上 http://，否则原样返回。</summary>
        public static string NormalizeUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return url;
            string lower = url.ToLower();
            if (lower.StartsWith("http://") || lower.StartsWith("https://") || lower.StartsWith("ftp://"))
                return url;
            return "http://" + url;
        }

        public static void OpenUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            url = NormalizeUrl(url.Trim());
            string lastErr = null;

            // 1) WM6 自带 IE Mobile
            if (TryStart("iexplore.exe", url, out lastErr)) return;
            if (TryStart("\\Windows\\iexplore.exe", url, out lastErr)) return;

            // 2) PC 兜底：用 ProcessStartInfo（CF 3.5 也有），PC 上一般会走 ShellExecute 走默认浏览器
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = url;
                Process.Start(psi);
                return;
            }
            catch (Exception ex) { lastErr = ex.Message; }

            string msg = I18n.T("msg.urlFallback");
            if (lastErr != null) msg += "\n(" + lastErr + ")";
            MessageBox.Show(msg + "\n\n" + url, I18n.T("msg.tip"));
        }

        public static string GetAppVersion()
        {
            try
            {
                Version v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                if (v != null) return "v" + v.Major + "." + v.Minor + "." + v.Build;
            }
            catch { }
            return "v1.1.0";
        }

        public static void ShowAbout()
        {
            string body = "QR Tool " + GetAppVersion() + "\n\n"
                + I18n.T("about.body") + "\n\n" + ProjectUrl + "\n\n" + I18n.T("about.openAsk");
            DialogResult r = MessageBox.Show(body, I18n.T("menu.about"),
                MessageBoxButtons.YesNo, MessageBoxIcon.None, MessageBoxDefaultButton.Button2);
            if (r == DialogResult.Yes) OpenUrl(ProjectUrl);
        }

        // CF 3.5 的 Process.Start 单参重载是 Process.Start(ProcessStartInfo)，
        // 不接受 string；想用 exe + 参数 走两参签名 Process.Start(filename, args)。
        private static bool TryStart(string exe, string args, out string error)
        {
            try
            {
                Process.Start(exe, args == null ? "" : args);
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
