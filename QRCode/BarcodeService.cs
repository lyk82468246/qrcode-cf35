using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace QRCode
{
    public sealed class DecodeOutcome
    {
        public bool Success;
        public string Text;
        public BarcodeFormat Format;
        public bool UsedFallback;
        public int ElapsedMs;
    }

    /// <summary>
    /// UI-free barcode encoding, downsampling, and two-stage decoding service.
    /// Shared between WinForms UI (CF 3.5) and desktop host regression tests (.NET 3.5).
    /// </summary>
    public static class BarcodeService
    {
        // Longest side cap in pixels before feeding bitmaps to ZXing.
        public const int MaxDecodeSide = 800;

        public static bool Is2D(BarcodeFormat f)
        {
            return f == BarcodeFormat.QR_CODE
                || f == BarcodeFormat.DATA_MATRIX
                || f == BarcodeFormat.AZTEC
                || f == BarcodeFormat.PDF_417;
        }

        public static Bitmap GenerateBitmap(BarcodeFormat format, string text, int boxW, int boxH)
        {
            if (string.IsNullOrEmpty(text))
                throw new ArgumentException("Content must not be empty.", "text");

            if (boxW < 32) boxW = 200;
            if (boxH < 32) boxH = 200;

            BarcodeWriterGeneric writer = new BarcodeWriterGeneric();
            writer.Format = format;

            if (Is2D(format))
            {
                int side = Math.Min(boxW, boxH);
                QrCodeEncodingOptions opts = new QrCodeEncodingOptions();
                opts.Width = side;
                opts.Height = side;
                opts.Margin = 1;
                opts.CharacterSet = "UTF-8";
                writer.Options = opts;
            }
            else
            {
                EncodingOptions opts = new EncodingOptions();
                opts.Width = boxW;
                opts.Height = Math.Min(boxH, 90);
                opts.Margin = 4;
                writer.Options = opts;
            }

            BitMatrix matrix = writer.Encode(text);
            return MatrixToBitmap(matrix);
        }

        public static Bitmap MatrixToBitmap(BitMatrix matrix)
        {
            int w = matrix.Width;
            int h = matrix.Height;
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            BitmapData data = bmp.LockBits(
                new Rectangle(0, 0, w, h),
                ImageLockMode.WriteOnly,
                PixelFormat.Format24bppRgb);
            try
            {
                int stride = data.Stride;
                byte[] buf = new byte[stride * h];
                for (int y = 0; y < h; y++)
                {
                    int row = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        byte v = matrix[x, y] ? (byte)0 : (byte)255;
                        int idx = row + x * 3;
                        buf[idx] = v;
                        buf[idx + 1] = v;
                        buf[idx + 2] = v;
                    }
                }
                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return bmp;
        }

        /// <summary>
        /// Loads an image and proportionally downsamples it when its longest side exceeds <paramref name="maxSide"/>.
        /// Disposes the original full-resolution bitmap immediately after scaling.
        /// </summary>
        public static Bitmap LoadDownsampled(string path, int maxSide)
        {
            Bitmap src = new Bitmap(path);
            int w = src.Width;
            int h = src.Height;
            int longest = w > h ? w : h;
            if (longest <= maxSide)
            {
                DiagLog.Info("LoadDownsampled: " + w + "x" + h + " (kept)");
                return src;
            }

            double s = (double)maxSide / longest;
            int nw = (int)(w * s); if (nw < 1) nw = 1;
            int nh = (int)(h * s); if (nh < 1) nh = 1;
            try
            {
                Bitmap small = new Bitmap(nw, nh);
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.DrawImage(src, new Rectangle(0, 0, nw, nh),
                                     new Rectangle(0, 0, w, h), GraphicsUnit.Pixel);
                }
                src.Dispose();
                DiagLog.Info("LoadDownsampled: " + w + "x" + h + " -> " + nw + "x" + nh);
                return small;
            }
            catch (Exception ex)
            {
                DiagLog.Error("LoadDownsampled fallback to original", ex);
                return src;
            }
        }

        /// <summary>
        /// Runs fast-path decode first (no rotation, no TryHarder), falling back to strict mode on miss.
        /// </summary>
        public static DecodeOutcome DecodeTwoStage(Bitmap bmp)
        {
            DecodeOutcome outcome = new DecodeOutcome();
            if (bmp == null) return outcome;

            int t0 = Environment.TickCount;
            BarcodeReader reader = new BarcodeReader();
            reader.AutoRotate = false;
            reader.Options.TryHarder = false;
            Result result = reader.Decode(bmp);

            if (result == null)
            {
                outcome.UsedFallback = true;
                reader.AutoRotate = true;
                reader.Options.TryHarder = true;
                result = reader.Decode(bmp);
            }

            outcome.ElapsedMs = unchecked(Environment.TickCount - t0);
            if (result != null)
            {
                outcome.Success = true;
                outcome.Text = result.Text;
                outcome.Format = result.BarcodeFormat;
            }

            DiagLog.Info("DecodeTwoStage: success=" + outcome.Success
                + " fallback=" + outcome.UsedFallback
                + " ms=" + outcome.ElapsedMs
                + (outcome.Success ? (" fmt=" + outcome.Format) : ""));
            return outcome;
        }
    }
}
