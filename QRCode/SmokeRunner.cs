using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using ZXing;

namespace QRCode
{
    /// <summary>
    /// Headless self-test runner invoked via `QRCode.exe --smoke-roundtrip <out_dir>`.
    /// Exercises real barcode generation, PNG persistence, downsampling, two-stage decoding,
    /// and atomic AppSettings recovery directly on the target device or desktop host.
    /// </summary>
    public static class SmokeRunner
    {
        public static int RunRoundtrip(string outDir)
        {
            if (string.IsNullOrEmpty(outDir))
                outDir = AppPaths.GetOutputDir();

            try
            {
                if (!Directory.Exists(outDir))
                    Directory.CreateDirectory(outDir);
            }
            catch { }

            string logPath = Path.Combine(outDir, "smoke.log");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("platform=" + Environment.OSVersion.Platform + " version=" + Environment.OSVersion.Version);

            try
            {
                // 1) QR Code (UTF-8 URL) generate -> PNG -> LoadDownsampled -> DecodeTwoStage
                string qrPayload = "https://github.com/lyk82468246/qrcode-cf35?smoke=1";
                string qrPath = Path.Combine(outDir, "smoke_qr.png");
                using (Bitmap bmp = BarcodeService.GenerateBitmap(BarcodeFormat.QR_CODE, qrPayload, 240, 240))
                {
                    StorageGuard.SaveBitmapSafe(bmp, qrPath, ImageFormat.Png);
                }
                using (Bitmap loaded = BarcodeService.LoadDownsampled(qrPath, BarcodeService.MaxDecodeSide))
                {
                    DecodeOutcome dec = BarcodeService.DecodeTwoStage(loaded);
                    if (!dec.Success || dec.Format != BarcodeFormat.QR_CODE || dec.Text != qrPayload)
                        throw new Exception("QR roundtrip mismatch: success=" + dec.Success + " fmt=" + dec.Format + " text=" + dec.Text);
                    sb.AppendLine("qr_ok=1 ms=" + dec.ElapsedMs + " fallback=" + dec.UsedFallback);
                }

                // 2) Code 128 generate -> PNG -> LoadDownsampled -> DecodeTwoStage
                string c128Payload = "CF35-SMOKE-128";
                string c128Path = Path.Combine(outDir, "smoke_c128.png");
                using (Bitmap bmp = BarcodeService.GenerateBitmap(BarcodeFormat.CODE_128, c128Payload, 300, 100))
                {
                    StorageGuard.SaveBitmapSafe(bmp, c128Path, ImageFormat.Png);
                }
                using (Bitmap loaded = BarcodeService.LoadDownsampled(c128Path, BarcodeService.MaxDecodeSide))
                {
                    DecodeOutcome dec = BarcodeService.DecodeTwoStage(loaded);
                    if (!dec.Success || dec.Format != BarcodeFormat.CODE_128 || dec.Text != c128Payload)
                        throw new Exception("Code128 roundtrip mismatch: success=" + dec.Success + " fmt=" + dec.Format + " text=" + dec.Text);
                    sb.AppendLine("c128_ok=1 ms=" + dec.ElapsedMs + " fallback=" + dec.UsedFallback);
                }

                // 3) Atomic AppSettings write + .bak recovery check
                string cfgPath = Path.Combine(outDir, "smoke_config.json");
                AppSettings s = AppSettings.LoadOrCreate(cfgPath);
                s.Language = "en";
                s.LastForm = "dec";
                s.LastDecodedText = qrPayload;
                s.Save();

                File.Copy(cfgPath, cfgPath + ".bak", true);
                using (StreamWriter w = new StreamWriter(cfgPath, false, Encoding.UTF8))
                    w.Write("{\"broken\":");
                AppSettings recovered = AppSettings.LoadOrCreate(cfgPath);
                if (recovered.LastDecodedText != qrPayload)
                    throw new Exception("AppSettings backup recovery failed");
                sb.AppendLine("settings_recovery_ok=1");

                // 4) Free-space check
                ulong freeBytes;
                bool hasFs = StorageGuard.TryGetFreeSpace(outDir, out freeBytes);
                sb.AppendLine("free_space_ok=" + (hasFs ? "1" : "0") + " bytes=" + freeBytes);

                sb.AppendLine("SMOKE_PASS");
                StorageGuard.WriteAllTextAtomic(logPath, sb.ToString());
                DiagLog.Info("SmokeRunner passed: " + logPath);
                return 0;
            }
            catch (Exception ex)
            {
                sb.AppendLine("SMOKE_FAIL: " + ex.GetType().Name + ": " + ex.Message);
                DiagLog.Error("SmokeRunner", ex);
                try { StorageGuard.WriteAllTextAtomic(logPath, sb.ToString()); }
                catch { }
                return 1;
            }
        }
    }
}
