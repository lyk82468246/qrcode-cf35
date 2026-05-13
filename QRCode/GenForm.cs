using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace QRCode
{
    public partial class GenForm : Form
    {
        private class FormatItem
        {
            public BarcodeFormat Format;
            public string DisplayKey;
            public FormatItem(BarcodeFormat f, string key) { Format = f; DisplayKey = key; }
            public override string ToString() { return I18n.T(DisplayKey); }
        }

        private bool _layoutReady;

        public GenForm()
        {
            InitializeComponent();
            // 同 DecForm：把窗体放到工作区（保留系统状态栏），不写死像素。
            try { this.Bounds = Screen.PrimaryScreen.WorkingArea; }
            catch { }
            PopulateFormats();
            ApplyState();
            ApplyTexts();
            UpdateMenuStates();
            I18n.LanguageChanged += new EventHandler(OnLanguageChanged);
            _layoutReady = true;
            RelayoutControls();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_layoutReady) RelayoutControls();
        }

        // 不依赖设计期 (240,268)，全部按 ClientSize + DPI 计算。
        private void RelayoutControls()
        {
            int cw = this.ClientSize.Width;
            int ch = this.ClientSize.Height;
            if (cw < 32 || ch < 32) return;

            float scale = 1f;
            try { using (Graphics g = this.CreateGraphics()) scale = g.DpiX / 96f; }
            catch { }
            if (scale < 0.5f) scale = 1f;

            int pad = (int)(5 * scale);
            int rowH = (int)(26 * scale);
            int labelW = (int)(46 * scale);
            int inputH = rowH * 3;
            int textPad = (int)(4 * scale);

            // 顶部：Type: [Combobox]
            int y = pad;
            lblGenType.Bounds = new Rectangle(pad, y + textPad, labelW, rowH);
            int cmbX = pad + labelW + pad;
            int cmbW = cw - pad - cmbX;
            if (cmbW < 30) cmbW = 30;
            cmbFormat.Bounds = new Rectangle(cmbX, y, cmbW, rowH);

            // 输入框
            y += rowH + pad;
            txtGenInput.Bounds = new Rectangle(pad, y, cw - 2 * pad, inputH);

            // 图片占剩余
            y += inputH + pad;
            int picH = ch - pad - y;
            if (picH < 50) picH = 50;
            picGen.Bounds = new Rectangle(pad, y, cw - 2 * pad, picH);
        }

        private void PopulateFormats()
        {
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.QR_CODE,     "fmt.qr"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.DATA_MATRIX, "fmt.datamatrix"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.AZTEC,       "fmt.aztec"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.PDF_417,     "fmt.pdf417"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.CODE_128,    "fmt.code128"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.CODE_39,     "fmt.code39"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.CODE_93,     "fmt.code93"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.CODABAR,     "fmt.codabar"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.ITF,         "fmt.itf"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.EAN_13,      "fmt.ean13"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.EAN_8,       "fmt.ean8"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.UPC_A,       "fmt.upca"));
            cmbFormat.Items.Add(new FormatItem(BarcodeFormat.UPC_E,       "fmt.upce"));
            cmbFormat.SelectedIndex = 0;
        }

        private void ApplyTexts()
        {
            this.Text = I18n.T("gen.title");
            lskMenu.Text = I18n.T("menu.more");
            miSwitchToDec.Text = I18n.T("menu.gen.toDec");
            miSave.Text = I18n.T("menu.gen.saveImg");
            miLang.Text = I18n.T("menu.language");
            miLangEn.Text = I18n.T("menu.lang.en");
            miLangZh.Text = I18n.T("menu.lang.zh");
            miAbout.Text = I18n.T("menu.about");
            miExit.Text = I18n.T("menu.exit");
            miGenerate.Text = I18n.T("menu.gen.generate");
            lblGenType.Text = I18n.T("label.type");

            // ComboBox 显示项依赖 FormatItem.ToString() 走 I18n.T，但 CF 不会自动重绘
            int sel = cmbFormat.SelectedIndex;
            object[] items = new object[cmbFormat.Items.Count];
            for (int i = 0; i < cmbFormat.Items.Count; i++) items[i] = cmbFormat.Items[i];
            cmbFormat.Items.Clear();
            for (int i = 0; i < items.Length; i++) cmbFormat.Items.Add(items[i]);
            if (sel >= 0 && sel < cmbFormat.Items.Count) cmbFormat.SelectedIndex = sel;
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (this.InvokeRequired) { this.BeginInvoke(new EventHandler(OnLanguageChanged), new object[] { sender, e }); return; }
            ApplyTexts();
        }

        private void ApplyState()
        {
            txtGenInput.Text = AppState.InputText;
            BarcodeFormat want = AppState.SelectedFormat;
            for (int i = 0; i < cmbFormat.Items.Count; i++)
            {
                FormatItem fi = cmbFormat.Items[i] as FormatItem;
                if (fi != null && fi.Format == want) { cmbFormat.SelectedIndex = i; break; }
            }
            if (AppState.GeneratedBitmap != null) picGen.Image = AppState.GeneratedBitmap;
        }

        private void SaveState()
        {
            AppState.InputText = txtGenInput.Text;
            FormatItem fi = cmbFormat.SelectedItem as FormatItem;
            if (fi != null) AppState.SelectedFormat = fi.Format;
            if (AppSettings.Current != null) AppSettings.Current.Save();
            // 注：LastForm 在 SwitchTo* 处维护，这里不再覆盖。
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            // 仅当用户真的点了"退出"才让窗体销毁；否则视作"隐藏到后台"。
            // 这样在 PC 上点 X、在 WM 上点 OK 都不会意外终止进程。
            if (!Program.ExitRequested)
            {
                e.Cancel = true;
                SaveState();
                if (Program.DecInstance != null && !Program.DecInstance.IsDisposed) Program.DecInstance.Show();
                this.Hide();
                return;
            }
            SaveState();
            I18n.LanguageChanged -= new EventHandler(OnLanguageChanged);
            base.OnClosing(e);
        }

        private void UpdateMenuStates()
        {
            miSave.Enabled = (AppState.GeneratedBitmap != null);
        }

        private static bool Is2D(BarcodeFormat f)
        {
            return f == BarcodeFormat.QR_CODE
                || f == BarcodeFormat.DATA_MATRIX
                || f == BarcodeFormat.AZTEC
                || f == BarcodeFormat.PDF_417;
        }

        private void Generate()
        {
            string text = txtGenInput.Text;
            if (text == null || text.Length == 0)
            {
                MessageBox.Show(I18n.T("msg.inputEmpty"), I18n.T("msg.tip"));
                return;
            }
            FormatItem fi = cmbFormat.SelectedItem as FormatItem;
            if (fi == null) return;

            try
            {
                BarcodeWriterGeneric writer = new BarcodeWriterGeneric();
                writer.Format = fi.Format;

                Size inner = picGen.GetInnerSize();
                int boxW = inner.Width;
                int boxH = inner.Height;
                if (boxW < 32) boxW = 200;
                if (boxH < 32) boxH = 200;

                if (Is2D(fi.Format))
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
                Bitmap bmp = MatrixToBitmap(matrix);
                Bitmap old = AppState.GeneratedBitmap;
                AppState.GeneratedBitmap = bmp;
                picGen.Image = bmp;
                if (old != null) old.Dispose();
                UpdateMenuStates();
            }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.T("msg.genFailed", ex.Message), I18n.T("msg.error"));
            }
        }

        private static Bitmap MatrixToBitmap(BitMatrix matrix)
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

        private void SaveImage()
        {
            if (AppState.GeneratedBitmap == null)
            {
                MessageBox.Show(I18n.T("msg.noImage"), I18n.T("msg.tip"));
                return;
            }
            try
            {
                string path = Path.Combine(AppPaths.GetOutputDir(),
                                           AppPaths.TimestampedName("qr", "png"));
                AppState.GeneratedBitmap.Save(path, ImageFormat.Png);
                MessageBox.Show(I18n.T("msg.savedAt", path), I18n.T("msg.tip"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.T("msg.saveFailed", ex.Message), I18n.T("msg.error"));
            }
        }

        private void SwitchToDecode()
        {
            SaveState();
            if (AppSettings.Current != null)
            {
                AppSettings.Current.LastForm = "dec";
                AppSettings.Current.Save();
            }
            if (Program.DecInstance != null && !Program.DecInstance.IsDisposed) Program.DecInstance.Show();
            this.Hide();
        }

        private void SetLang(string lang)
        {
            I18n.Current = lang;
            if (AppSettings.Current != null)
            {
                AppSettings.Current.Language = lang;
                AppSettings.Current.Save();
            }
        }

        private void miGenerate_Click(object sender, EventArgs e) { Generate(); }
        private void miSave_Click(object sender, EventArgs e) { SaveImage(); }
        private void miSwitchToDec_Click(object sender, EventArgs e) { SwitchToDecode(); }
        private void miLangEn_Click(object sender, EventArgs e) { SetLang(I18n.LangEn); }
        private void miLangZh_Click(object sender, EventArgs e) { SetLang(I18n.LangZh); }
        private void miExit_Click(object sender, EventArgs e) { Program.RequestExit(); }
        private void miAbout_Click(object sender, EventArgs e) { UrlHelper.ShowAbout(); }
    }
}
