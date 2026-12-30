using System;
using System.Windows.Forms;

namespace QRCode
{
    static class Program
    {
        // 两个窗体在进程生命期内常驻。CF 3.5 不允许同进程内多次 Application.Run，
        // 切换 = Show/Hide，而非 Close+重新 Run（之前那种写法会让模拟器进程直接退出）。
        public static GenForm GenInstance;
        public static DecForm DecInstance;

        // 真正退出标志。OnClosing 用它避免递归关闭。
        public static bool ExitRequested;

        [MTAThread]
        static int Main(string[] args)
        {
            string smokeDir = ParseCliFlags(args);
            DiagLog.Info("Startup platform=" + Environment.OSVersion.Platform
                + " version=" + Environment.OSVersion.Version);

            if (smokeDir != null)
            {
                return SmokeRunner.RunRoundtrip(smokeDir);
            }

            AppSettings cfg = AppSettings.LoadOrCreate();
            if (!string.IsNullOrEmpty(cfg.Language)) I18n.Current = cfg.Language;

            GenInstance = new GenForm();
            DecInstance = new DecForm();

            Form start = (cfg.LastForm == "dec") ? (Form)DecInstance : GenInstance;

            // 只有一次 Application.Run；start 是"锚窗体"，它真正关闭时消息泵才退出。
            try
            {
                Application.Run(start);
            }
            finally
            {
                AppState.DisposeBitmaps();
                DiagLog.Info("Shutdown complete");
            }
            return 0;
        }

        private static string ParseCliFlags(string[] args)
        {
            string smokeDir = null;
            if (args == null) return null;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.IsNullOrEmpty(a)) continue;
                if (a == "--diag-log")
                {
                    DiagLog.Enable(null);
                }
                else if (a == "--smoke-roundtrip")
                {
                    if (i + 1 < args.Length && !string.IsNullOrEmpty(args[i + 1]))
                        smokeDir = args[++i];
                    else
                        smokeDir = "";
                }
            }
            return smokeDir;
        }

        public static void RequestExit()
        {
            if (ExitRequested) return;
            ExitRequested = true;
            DiagLog.Info("Exit requested");
            // 关闭顺序：两个窗体都关一遍，让锚窗体退出 Application.Run。
            try { if (DecInstance != null && !DecInstance.IsDisposed) DecInstance.Close(); } catch { }
            try { if (GenInstance != null && !GenInstance.IsDisposed) GenInstance.Close(); } catch { }
        }
    }
}
