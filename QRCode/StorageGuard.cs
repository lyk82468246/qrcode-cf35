using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace QRCode
{
    /// <summary>
    /// Power-loss-safe atomic file persistence and pre-write free-space checks
    /// compatible with .NET Compact Framework 3.5 (no File.Replace / MoveFileEx).
    /// </summary>
    public static class StorageGuard
    {
        public const long MinConfigFreeBytes = 32 * 1024;
        public const long MinMediaFreeBytes = 256 * 1024;

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        [DllImport("coredll.dll", EntryPoint = "GetDiskFreeSpaceExW", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetDiskFreeSpaceExCe(
            string directoryName,
            out ulong freeBytesAvailable,
            out ulong totalBytes,
            out ulong totalFreeBytes);

        [DllImport("kernel32.dll", EntryPoint = "GetDiskFreeSpaceExW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetDiskFreeSpaceExWin32(
            string directoryName,
            out ulong freeBytesAvailable,
            out ulong totalBytes,
            out ulong totalFreeBytes);

        /// <summary>
        /// Queries free space on the volume containing <paramref name="targetPath"/>.
        /// Returns true if the OS reported free bytes, false if unavailable.
        /// </summary>
        public static bool TryGetFreeSpace(string targetPath, out ulong freeBytes)
        {
            freeBytes = 0;
            if (string.IsNullOrEmpty(targetPath)) return false;

            string dir = targetPath;
            try
            {
                if (!Directory.Exists(dir))
                {
                    string parent = Path.GetDirectoryName(dir);
                    if (!string.IsNullOrEmpty(parent)) dir = parent;
                }
                if (string.IsNullOrEmpty(dir)) dir = "\\";

                ulong total, totalFree;
                bool ok;
                if (Environment.OSVersion.Platform == PlatformID.WinCE)
                    ok = GetDiskFreeSpaceExCe(dir, out freeBytes, out total, out totalFree);
                else
                    ok = GetDiskFreeSpaceExWin32(dir, out freeBytes, out total, out totalFree);
                return ok;
            }
            catch (Exception ex)
            {
                DiagLog.Error("StorageGuard.TryGetFreeSpace", ex);
                return false;
            }
        }

        /// <summary>
        /// Returns false only when free space is definitely known to be below <paramref name="minBytes"/>.
        /// </summary>
        public static bool HasEnoughSpace(string targetPath, long minBytes)
        {
            if (minBytes <= 0) return true;
            ulong freeBytes;
            if (!TryGetFreeSpace(targetPath, out freeBytes)) return true;
            return freeBytes >= (ulong)minBytes;
        }

        /// <summary>
        /// Writes UTF-8 text atomically using .tmp -> Flush -> .bak -> Move -> delete .bak.
        /// </summary>
        public static void WriteAllTextAtomic(string path, string content)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentNullException("path");
            if (content == null) content = "";

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string tmpPath = path + ".tmp";
            string bakPath = path + ".bak";

            try
            {
                if (File.Exists(tmpPath)) File.Delete(tmpPath);
                byte[] bytes = Utf8NoBom.GetBytes(content);
                using (FileStream fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush();
                }

                bool hadOriginal = File.Exists(path);
                if (hadOriginal)
                {
                    if (File.Exists(bakPath)) File.Delete(bakPath);
                    File.Move(path, bakPath);
                }

                File.Move(tmpPath, path);

                if (File.Exists(bakPath))
                {
                    try { File.Delete(bakPath); }
                    catch { }
                }
            }
            catch
            {
                try { if (File.Exists(tmpPath)) File.Delete(tmpPath); }
                catch { }
                try
                {
                    if (!File.Exists(path) && File.Exists(bakPath))
                        File.Move(bakPath, path);
                }
                catch { }
                throw;
            }
        }

        /// <summary>
        /// Returns candidate file paths in priority order (primary, .bak, .tmp) for recovery reads.
        /// </summary>
        public static string[] GetRecoveryCandidates(string path)
        {
            return new string[] { path, path + ".bak", path + ".tmp" };
        }

        /// <summary>
        /// Saves a bitmap to disk and deletes any partial output if writing fails.
        /// </summary>
        public static void SaveBitmapSafe(Bitmap bmp, string path, ImageFormat format)
        {
            if (bmp == null) throw new ArgumentNullException("bmp");
            if (string.IsNullOrEmpty(path)) throw new ArgumentNullException("path");

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            try
            {
                bmp.Save(path, format);
            }
            catch
            {
                try { if (File.Exists(path)) File.Delete(path); }
                catch { }
                throw;
            }
        }
    }
}
