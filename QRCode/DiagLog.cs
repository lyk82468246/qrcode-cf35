using System;
using System.IO;
using System.Text;

namespace QRCode
{
    /// <summary>
    /// 128 KiB bounded diagnostic logger for field troubleshooting.
    /// Enabled automatically in Debug builds; opt-in via --diag-log in Release builds.
    /// </summary>
    public static class DiagLog
    {
        public const int MaxBytes = 128 * 1024;

        private static readonly object _sync = new object();
        private static bool _enabled;
        private static bool _truncated;
        private static string _logPath;
        private static long _written;

        static DiagLog()
        {
#if DEBUG
            Enable(null);
#endif
        }

        public static bool Enabled
        {
            get { lock (_sync) { return _enabled; } }
        }

        public static string LogPath
        {
            get { lock (_sync) { return _logPath; } }
        }

        public static void Enable(string customPath)
        {
            lock (_sync)
            {
                _logPath = string.IsNullOrEmpty(customPath) ? ResolveDefaultPath() : customPath;
                _enabled = true;
                _truncated = false;
                _written = 0;
                try
                {
                    string dir = Path.GetDirectoryName(_logPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);
                    if (File.Exists(_logPath))
                        _written = new FileInfo(_logPath).Length;
                    if (_written >= MaxBytes)
                        _truncated = true;
                }
                catch
                {
                    _enabled = false;
                }
            }
        }

        public static void Disable()
        {
            lock (_sync)
            {
                _enabled = false;
                _truncated = false;
                _written = 0;
                _logPath = null;
            }
        }

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        public static void Error(string context, Exception ex)
        {
            string msg = context;
            if (ex != null)
                msg = context + ": " + ex.GetType().Name + ": " + ex.Message;
            Write("ERR ", msg);
        }

        private static void Write(string level, string message)
        {
            lock (_sync)
            {
                if (!_enabled || _truncated || string.IsNullOrEmpty(_logPath))
                    return;

                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")
                    + " [" + level + "] "
                    + (message == null ? "" : message)
                    + "\r\n";

                try
                {
                    byte[] data = Encoding.UTF8.GetBytes(line);
                    if (_written + data.Length > MaxBytes)
                    {
                        byte[] marker = Encoding.UTF8.GetBytes("--- [truncated at 128 KiB limit] ---\r\n");
                        int remain = (int)(MaxBytes - _written);
                        if (remain > 0)
                        {
                            using (FileStream fs = new FileStream(_logPath, FileMode.Append, FileAccess.Write, FileShare.Read))
                            {
                                fs.Write(marker, 0, Math.Min(remain, marker.Length));
                                fs.Flush();
                            }
                            _written += Math.Min(remain, marker.Length);
                        }
                        _truncated = true;
                        return;
                    }

                    using (FileStream fs = new FileStream(_logPath, FileMode.Append, FileAccess.Write, FileShare.Read))
                    {
                        fs.Write(data, 0, data.Length);
                        fs.Flush();
                    }
                    _written += data.Length;
                }
                catch
                {
                    // Never allow logging failures to disrupt app flow.
                }
            }
        }

        private static string ResolveDefaultPath()
        {
            if (Environment.OSVersion.Platform == PlatformID.WinCE)
            {
                try
                {
                    if (Directory.Exists("\\Temp"))
                        return "\\Temp\\qrcode-debug.log";
                }
                catch { }
                return Path.Combine(AppPaths.GetOutputDir(), "qrcode-debug.log");
            }

            try
            {
                string tmp = Path.GetTempPath();
                if (!string.IsNullOrEmpty(tmp))
                    return Path.Combine(tmp, "qrcode-debug.log");
            }
            catch { }
            return Path.Combine(AppPaths.GetOutputDir(), "qrcode-debug.log");
        }
    }
}
