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

        // 真正退出标志。OnClosing 用它区分"切换隐藏"与"用户点了退出"。
        public static bool ExitRequested;

        [MTAThread]
        static void Main()
        {
            AppSettings cfg = AppSettings.LoadOrCreate();
            if (!string.IsNullOrEmpty(cfg.Language)) I18n.Current = cfg.Language;

            GenInstance = new GenForm();
            DecInstance = new DecForm();

            Form start = (cfg.LastForm == "dec") ? (Form)DecInstance : GenInstance;

            // 只有一次 Application.Run；start 是"锚窗体"，它真正关闭时消息泵才退出。
            Application.Run(start);
        }

        public static void RequestExit()
        {
            ExitRequested = true;
            // 关闭顺序：先关非锚窗体，再关锚窗体让 Application.Run 返回。
            // 因为我们不知道哪一个是锚（取决于启动时的 LastForm），都关一遍即可。
            try { if (DecInstance != null && !DecInstance.IsDisposed) DecInstance.Close(); } catch { }
            try { if (GenInstance != null && !GenInstance.IsDisposed) GenInstance.Close(); } catch { }
        }
    }
}
