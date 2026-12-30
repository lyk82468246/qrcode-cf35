using System.Drawing;
using ZXing;

namespace QRCode
{
    /// <summary>
    /// 仅活在内存里的运行时状态（位图等）。可持久化的设置都在 <see cref="AppSettings"/>。
    /// </summary>
    internal static class AppState
    {
        public static Bitmap GeneratedBitmap;
        public static Bitmap LoadedBitmap;

        public static void ClearLoadedBitmap()
        {
            Bitmap old = LoadedBitmap;
            LoadedBitmap = null;
            if (old != null) old.Dispose();
        }

        public static void DisposeBitmaps()
        {
            Bitmap gen = GeneratedBitmap;
            GeneratedBitmap = null;
            if (gen != null)
            {
                try { gen.Dispose(); }
                catch { }
            }

            Bitmap loaded = LoadedBitmap;
            LoadedBitmap = null;
            if (loaded != null)
            {
                try { loaded.Dispose(); }
                catch { }
            }
        }

        // -- 持久化字段的便捷转发，背后实际写 AppSettings --

        public static string InputText
        {
            get { return AppSettings.Current != null ? (AppSettings.Current.LastInputText ?? "Hello") : "Hello"; }
            set { if (AppSettings.Current != null) AppSettings.Current.LastInputText = value; }
        }

        public static BarcodeFormat SelectedFormat
        {
            get
            {
                string s = AppSettings.Current != null ? AppSettings.Current.LastFormat : null;
                if (string.IsNullOrEmpty(s)) return BarcodeFormat.QR_CODE;
                try { return (BarcodeFormat)System.Enum.Parse(typeof(BarcodeFormat), s, false); }
                catch { return BarcodeFormat.QR_CODE; }
            }
            set { if (AppSettings.Current != null) AppSettings.Current.LastFormat = value.ToString(); }
        }

        public static string LoadedFilePath
        {
            get { return AppSettings.Current != null ? AppSettings.Current.LastFilePath : null; }
            set { if (AppSettings.Current != null) AppSettings.Current.LastFilePath = value; }
        }

        public static string LastDecodedText
        {
            get { return AppSettings.Current != null ? AppSettings.Current.LastDecodedText : null; }
            set { if (AppSettings.Current != null) AppSettings.Current.LastDecodedText = value; }
        }

        public static string LastDecodedFormat
        {
            get { return AppSettings.Current != null ? AppSettings.Current.LastDecodedFormat : null; }
            set { if (AppSettings.Current != null) AppSettings.Current.LastDecodedFormat = value; }
        }
    }
}
