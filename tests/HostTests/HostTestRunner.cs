using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using QRCode;
using ZXing;

namespace HostTests
{
    internal static class HostTestRunner
    {
        private static int _passed;
        private static int _failed;

        static int Main()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "qrcode-cf35-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            try
            {
                Run("Json round-trip and error handling", delegate { TestJson(); });
                Run("UrlHelper detection and normalization", delegate { TestUrlHelper(); });
                Run("I18n switching, formatting and events", delegate { TestI18n(); });
                Run("DiagLog 128 KiB bounded truncation", delegate { TestDiagLog(tempRoot); });
                Run("StorageGuard free-space and atomic write", delegate { TestStorageGuard(tempRoot); });
                Run("AppSettings atomic save and .bak/.tmp recovery", delegate { TestAppSettingsRecovery(tempRoot); });
                Run("BarcodeService LoadDownsampled scaling", delegate { TestLoadDownsampled(tempRoot); });
                Run("BarcodeService all 13 formats encode/decode round-trip", delegate { TestAll13BarcodeFormats(tempRoot); });
                Run("SmokeRunner headless roundtrip gate", delegate { TestSmokeRunner(tempRoot); });
            }
            finally
            {
                DiagLog.Disable();
                try { Directory.Delete(tempRoot, true); }
                catch { }
            }

            Console.WriteLine();
            Console.WriteLine("HostTests summary: " + _passed + " passed, " + _failed + " failed.");
            return _failed == 0 ? 0 : 1;
        }

        private delegate void TestAction();

        private static void Run(string name, TestAction action)
        {
            try
            {
                action();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " -> " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void Assert(bool cond, string message)
        {
            if (!cond) throw new Exception("Assertion failed: " + message);
        }

        private static void AssertEqual(string expected, string actual, string label)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
                throw new Exception(label + ": expected '" + expected + "' but got '" + actual + "'");
        }

        private static void TestJson()
        {
            Dictionary<string, object> obj = new Dictionary<string, object>();
            obj["str"] = "hello \"world\"\n\t\\中文";
            obj["num"] = 42L;
            obj["flt"] = 3.25;
            obj["ok"] = true;
            obj["nil"] = null;
            List<object> arr = new List<object>();
            arr.Add("a");
            arr.Add(123L);
            obj["arr"] = arr;

            string json = Json.Stringify(obj);
            Dictionary<string, object> parsed = Json.ParseObject(json);
            AssertEqual("hello \"world\"\n\t\\中文", JsonHelpers.AsString(parsed, "str"), "json str");
            Assert(JsonHelpers.AsLong(parsed, "num", -1) == 42L, "json num");
            Assert(JsonHelpers.AsBool(parsed, "ok", false), "json bool");
            Assert(JsonHelpers.AsString(parsed, "nil") == null, "json null");
            Assert(JsonHelpers.AsLong(parsed, "missing", 99) == 99L, "json fallback long");

            // Unicode escape decoding
            Dictionary<string, object> u = Json.ParseObject("{\"k\":\"\\u4e2d\\u6587\"}");
            AssertEqual("中文", JsonHelpers.AsString(u, "k"), "json unicode escape");

            // Malformed JSON must throw FormatException
            bool threw = false;
            try { Json.ParseObject("{\"broken\":"); }
            catch (System.FormatException) { threw = true; }
            Assert(threw, "malformed JSON should throw FormatException");
        }

        private static void TestUrlHelper()
        {
            Assert(UrlHelper.LooksLikeUrl("http://example.com"), "http url");
            Assert(UrlHelper.LooksLikeUrl("https://github.com/lyk82468246/qrcode-cf35"), "https url");
            Assert(UrlHelper.LooksLikeUrl("ftp://files.example.org/a.bin"), "ftp url");
            Assert(UrlHelper.LooksLikeUrl("www.example.com"), "www url");
            Assert(UrlHelper.LooksLikeUrl("github.com/foo/bar?x=1#top"), "bare domain with path");
            Assert(UrlHelper.LooksLikeUrl("example.cn:8080/test"), "bare domain with port");

            Assert(!UrlHelper.LooksLikeUrl(null), "null");
            Assert(!UrlHelper.LooksLikeUrl(""), "empty");
            Assert(!UrlHelper.LooksLikeUrl("abc"), "short");
            Assert(!UrlHelper.LooksLikeUrl("visit github.com now"), "text with spaces");
            Assert(!UrlHelper.LooksLikeUrl("www.x"), "www without second dot");
            Assert(!UrlHelper.LooksLikeUrl("foo.unknownxyz"), "unlisted tld");

            AssertEqual("http://github.com/foo", UrlHelper.NormalizeUrl("github.com/foo"), "normalize bare");
            AssertEqual("https://example.com", UrlHelper.NormalizeUrl("https://example.com"), "normalize https");
        }

        private static void TestI18n()
        {
            int changes = 0;
            EventHandler handler = delegate(object s, EventArgs e) { changes++; };
            I18n.LanguageChanged += handler;
            try
            {
                I18n.Current = I18n.LangEn;
                AssertEqual("QR Tool - Generate", I18n.T("gen.title"), "en title");
                AssertEqual("Saved:\nC:\\a.png", I18n.T("msg.savedAt", "C:\\a.png"), "en format");

                I18n.Current = I18n.LangZh;
                AssertEqual("QR 工具 - 生成", I18n.T("gen.title"), "zh title");
                Assert(changes >= 1, "LanguageChanged should fire on switch");
            }
            finally
            {
                I18n.LanguageChanged -= handler;
            }
        }

        private static void TestDiagLog(string tempRoot)
        {
            string logPath = Path.Combine(tempRoot, "diag.log");
            DiagLog.Enable(logPath);
            string chunk = new string('A', 2000);
            for (int i = 0; i < 100; i++)
                DiagLog.Info("iter=" + i + " " + chunk);
            DiagLog.Disable();

            Assert(File.Exists(logPath), "diag log created");
            FileInfo fi = new FileInfo(logPath);
            Assert(fi.Length <= DiagLog.MaxBytes, "diag log exceeds 128 KiB cap: " + fi.Length);
            string text = File.ReadAllText(logPath, Encoding.UTF8);
            Assert(text.IndexOf("truncated", StringComparison.OrdinalIgnoreCase) >= 0, "diag log missing truncation marker");
        }

        private static void TestStorageGuard(string tempRoot)
        {
            ulong free;
            Assert(StorageGuard.TryGetFreeSpace(tempRoot, out free), "TryGetFreeSpace should succeed on host");
            Assert(free > 0, "free space > 0");
            Assert(StorageGuard.HasEnoughSpace(tempRoot, 1024), "HasEnoughSpace 1KB");

            string p = Path.Combine(tempRoot, "atomic.txt");
            StorageGuard.WriteAllTextAtomic(p, "first-version");
            AssertEqual("first-version", File.ReadAllText(p, Encoding.UTF8), "atomic first write");

            StorageGuard.WriteAllTextAtomic(p, "second-version-中文");
            AssertEqual("second-version-中文", File.ReadAllText(p, Encoding.UTF8), "atomic overwrite");
            Assert(!File.Exists(p + ".tmp"), ".tmp cleaned up");
            Assert(!File.Exists(p + ".bak"), ".bak cleaned up");
        }

        private static void TestAppSettingsRecovery(string tempRoot)
        {
            string cfgPath = Path.Combine(tempRoot, "config.json");
            AppSettings s = AppSettings.LoadOrCreate(cfgPath);
            s.Language = "zh";
            s.LastForm = "dec";
            s.LastInputText = "https://example.com";
            s.LastFormat = "QR_CODE";
            s.LastDecodedText = "decoded-ok";
            s.LastDecodedFormat = "QR_CODE";
            s.GenHistory.Add("item-1");
            s.Save();

            AppSettings loaded = AppSettings.LoadOrCreate(cfgPath);
            AssertEqual("zh", loaded.Language, "settings lang");
            AssertEqual("dec", loaded.LastForm, "settings form");
            AssertEqual("https://example.com", loaded.LastInputText, "settings input");
            AssertEqual("decoded-ok", loaded.LastDecodedText, "settings decoded");
            Assert(loaded.GenHistory.Count == 1 && loaded.GenHistory[0] == "item-1", "settings history");

            // Simulate power-loss corruption of primary file while .bak holds last good state
            File.Copy(cfgPath, cfgPath + ".bak", true);
            File.WriteAllText(cfgPath, "{\"corrupted\":", Encoding.UTF8);

            AppSettings recovered = AppSettings.LoadOrCreate(cfgPath);
            AssertEqual("decoded-ok", recovered.LastDecodedText, "recovered from .bak");
            AssertEqual("zh", recovered.Language, "recovered lang from .bak");

            // Simulate missing primary & .bak, valid .tmp
            File.Delete(cfgPath);
            File.Move(cfgPath + ".bak", cfgPath + ".tmp");
            AppSettings recoveredTmp = AppSettings.LoadOrCreate(cfgPath);
            AssertEqual("https://example.com", recoveredTmp.LastInputText, "recovered from .tmp");
        }

        private static void TestLoadDownsampled(string tempRoot)
        {
            string bigPath = Path.Combine(tempRoot, "big.png");
            using (Bitmap big = new Bitmap(1600, 1200, PixelFormat.Format24bppRgb))
            {
                StorageGuard.SaveBitmapSafe(big, bigPath, ImageFormat.Png);
            }

            using (Bitmap scaled = BarcodeService.LoadDownsampled(bigPath, BarcodeService.MaxDecodeSide))
            {
                Assert(scaled.Width == 800 && scaled.Height == 600,
                    "expected 800x600 but got " + scaled.Width + "x" + scaled.Height);
            }

            string smallPath = Path.Combine(tempRoot, "small.png");
            using (Bitmap small = new Bitmap(320, 240, PixelFormat.Format24bppRgb))
            {
                StorageGuard.SaveBitmapSafe(small, smallPath, ImageFormat.Png);
            }

            using (Bitmap kept = BarcodeService.LoadDownsampled(smallPath, BarcodeService.MaxDecodeSide))
            {
                Assert(kept.Width == 320 && kept.Height == 240,
                    "expected 320x240 but got " + kept.Width + "x" + kept.Height);
            }
        }

        private struct BarcodeCase
        {
            public BarcodeFormat Format;
            public string Payload;
            public string ExpectedDecoded;
            public BarcodeCase(BarcodeFormat f, string p, string exp)
            {
                Format = f;
                Payload = p;
                ExpectedDecoded = exp;
            }
        }

        private static void TestAll13BarcodeFormats(string tempRoot)
        {
            BarcodeCase[] cases = new BarcodeCase[]
            {
                new BarcodeCase(BarcodeFormat.QR_CODE,     "https://github.com/lyk82468246/qrcode-cf35?lang=中文", "https://github.com/lyk82468246/qrcode-cf35?lang=中文"),
                new BarcodeCase(BarcodeFormat.DATA_MATRIX, "DM-TEST-2026",      "DM-TEST-2026"),
                new BarcodeCase(BarcodeFormat.AZTEC,       "AZTEC-CF35-HELLO",  "AZTEC-CF35-HELLO"),
                new BarcodeCase(BarcodeFormat.PDF_417,     "PDF417-PAYLOAD-123","PDF417-PAYLOAD-123"),
                new BarcodeCase(BarcodeFormat.CODE_128,    "CODE128-ABC-987",   "CODE128-ABC-987"),
                new BarcodeCase(BarcodeFormat.CODE_39,     "CODE39-1234",       "CODE39-1234"),
                new BarcodeCase(BarcodeFormat.CODE_93,     "CODE93-TEST",       "CODE93-TEST"),
                new BarcodeCase(BarcodeFormat.CODABAR,     "A1234567B",         "1234567"),
                new BarcodeCase(BarcodeFormat.ITF,         "1234567890",        "1234567890"),
                new BarcodeCase(BarcodeFormat.EAN_13,      "5901234123457",     "5901234123457"),
                new BarcodeCase(BarcodeFormat.EAN_8,       "96385074",          "96385074"),
                new BarcodeCase(BarcodeFormat.UPC_A,       "036000291452",      "036000291452"),
                new BarcodeCase(BarcodeFormat.UPC_E,       "01234565",          "01234565")
            };

            for (int i = 0; i < cases.Length; i++)
            {
                BarcodeCase c = cases[i];
                int w = BarcodeService.Is2D(c.Format) ? 260 : 320;
                int h = BarcodeService.Is2D(c.Format) ? 260 : 120;
                using (Bitmap bmp = BarcodeService.GenerateBitmap(c.Format, c.Payload, w, h))
                {
                    Assert(bmp.Width > 0 && bmp.Height > 0, c.Format + " empty bitmap");

                    // Save to PNG and reload via LoadDownsampled to verify real file I/O path too
                    string imgPath = Path.Combine(tempRoot, "fmt_" + c.Format + ".png");
                    StorageGuard.SaveBitmapSafe(bmp, imgPath, ImageFormat.Png);

                    using (Bitmap loaded = BarcodeService.LoadDownsampled(imgPath, BarcodeService.MaxDecodeSide))
                    {
                        DecodeOutcome res = BarcodeService.DecodeTwoStage(loaded);
                        Assert(res.Success, c.Format + " failed to decode");
                        Assert(res.Format == c.Format, c.Format + " decoded format mismatch: " + res.Format);
                        // Codabar decoders may or may not strip start/stop guard characters
                        if (c.Format == BarcodeFormat.CODABAR)
                        {
                            Assert(res.Text == c.ExpectedDecoded || res.Text == c.Payload,
                                "CODABAR decoded text mismatch: " + res.Text);
                        }
                        else
                        {
                            AssertEqual(c.ExpectedDecoded, res.Text, c.Format + " decoded text");
                        }
                    }
                }
            }
        }

        private static void TestSmokeRunner(string tempRoot)
        {
            string smokeDir = Path.Combine(tempRoot, "smoke-out");
            int rc = SmokeRunner.RunRoundtrip(smokeDir);
            Assert(rc == 0, "SmokeRunner returned non-zero: " + rc);

            string logPath = Path.Combine(smokeDir, "smoke.log");
            Assert(File.Exists(logPath), "smoke.log missing");
            string logText = File.ReadAllText(logPath, Encoding.UTF8);
            Assert(logText.IndexOf("SMOKE_PASS", StringComparison.Ordinal) >= 0, "smoke.log missing SMOKE_PASS");
            Assert(File.Exists(Path.Combine(smokeDir, "smoke_qr.png")), "smoke_qr.png missing");
            Assert(File.Exists(Path.Combine(smokeDir, "smoke_c128.png")), "smoke_c128.png missing");
        }
    }
}
