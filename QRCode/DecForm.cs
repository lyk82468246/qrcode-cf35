using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ZXing;

namespace QRCode
{
    public partial class DecForm : Form
    {
        // 解码用的最大边长（像素）：大于这个就先按比例缩小再喂给 ZXing。
        // 这是 WM6 真机上把"3 分钟解码"压回 1~2 秒的关键。
        private const int MaxDecodeSide = 800;

        private bool _layoutReady;

        public DecForm()
        {
            InitializeComponent();
            // 设计期 ClientSize 是 QVGA 占位，这里改成"工作区"——
            // WorkingArea 由 OS 算好（已排除顶部系统状态栏），不需要任何硬编码像素。
            try { this.Bounds = Screen.PrimaryScreen.WorkingArea; }
            catch { }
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

        // 不依赖设计期的 (240,268)，所有位置都按当前 ClientSize + DPI 计算。
        // 这样 QVGA / VGA / WVGA 都能正确铺满屏幕。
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
            int btnW = (int)(60 * scale);
            int detectedH = (int)(20 * scale);
            int resultH = rowH * 3;
            int textPad = (int)(4 * scale);

            // 顶部：File: [path] [Browse]
            int y = pad;
            lblPath.Bounds = new Rectangle(pad, y + textPad, labelW, rowH);
            btnBrowse.Bounds = new Rectangle(cw - pad - btnW, y, btnW, rowH);
            int filePathX = pad + labelW + pad;
            int filePathW = btnBrowse.Left - pad - filePathX;
            if (filePathW < 30) filePathW = 30;
            txtFilePath.Bounds = new Rectangle(filePathX, y, filePathW, rowH);

            // 底部：result 多行 + 识别类型
            int by = ch - pad - resultH;
            txtResult.Bounds = new Rectangle(pad, by, cw - 2 * pad, resultH);
            by -= pad + detectedH;
            lblFormat.Bounds = new Rectangle(pad, by, cw - 2 * pad, detectedH);

            // 中间：图片预览占剩余空间
            int picY = y + rowH + pad;
            int picH = by - pad - picY;
            if (picH < 50) picH = 50;
            picDec.Bounds = new Rectangle(pad, picY, cw - 2 * pad, picH);
        }

        private void ApplyTexts()
        {
            this.Text = I18n.T("dec.title");
            lskMenu.Text = I18n.T("menu.more");
            miSwitchToGen.Text = I18n.T("menu.dec.toGen");
            miSaveText.Text = I18n.T("menu.dec.saveText");
            miLang.Text = I18n.T("menu.language");
            miLangEn.Text = I18n.T("menu.lang.en");
            miLangZh.Text = I18n.T("menu.lang.zh");
            miAbout.Text = I18n.T("menu.about");
            miExit.Text = I18n.T("menu.exit");
            miScan.Text = I18n.T("menu.dec.scan");
            lblPath.Text = I18n.T("label.file");
            btnBrowse.Text = I18n.T("label.browse");

            // 重新格式化已显示的"文件:"和"类型:"行
            string fp = AppState.LoadedFilePath;
            txtFilePath.Text = string.IsNullOrEmpty(fp) ? "" : Path.GetFileName(fp);

            string df = AppState.LastDecodedFormat;
            if (string.IsNullOrEmpty(df)) lblFormat.Text = I18n.T("label.detected");
            else lblFormat.Text = I18n.T("label.detectedFmt", df);
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (this.InvokeRequired) { this.BeginInvoke(new EventHandler(OnLanguageChanged), new object[] { sender, e }); return; }
            ApplyTexts();
        }

        private void ApplyState()
        {
            // 优先用内存里的 LoadedBitmap；否则尝试根据上次的路径重新加载
            if (AppState.LoadedBitmap == null && !string.IsNullOrEmpty(AppState.LoadedFilePath))
            {
                try
                {
                    if (File.Exists(AppState.LoadedFilePath))
                        AppState.LoadedBitmap = LoadDownsampled(AppState.LoadedFilePath, MaxDecodeSide);
                }
                catch { /* 上次的文件没了/读不动就算了 */ }
            }
            if (AppState.LoadedBitmap != null) picDec.Image = AppState.LoadedBitmap;
            if (AppState.LastDecodedText != null) txtResult.Text = AppState.LastDecodedText;
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!Program.ExitRequested)
            {
                e.Cancel = true;
                if (AppSettings.Current != null) AppSettings.Current.Save();
                if (Program.GenInstance != null && !Program.GenInstance.IsDisposed) Program.GenInstance.Show();
                this.Hide();
                return;
            }
            if (AppSettings.Current != null) AppSettings.Current.Save();
            I18n.LanguageChanged -= new EventHandler(OnLanguageChanged);
            base.OnClosing(e);
        }

        private void UpdateMenuStates()
        {
            miSaveText.Enabled = (txtResult.Text != null && txtResult.Text.Length > 0);
        }

        private void Browse()
        {
            // 不用 using 块：对齐 LocalSend 的做法，避免 CF 的 OFD 与 Dispose 模式偶发冲突
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = I18n.T("filter.images");
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                if (!string.IsNullOrEmpty(ofd.FileName) && File.Exists(ofd.FileName))
                    LoadAndDecode(ofd.FileName);
            }
        }

        private void LoadAndDecode(string path)
        {
            Bitmap newBmp;
            try
            {
                newBmp = LoadDownsampled(path, MaxDecodeSide);
            }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.T("msg.loadFailed", ex.Message), I18n.T("msg.error"));
                return;
            }

            Bitmap old = AppState.LoadedBitmap;
            AppState.LoadedBitmap = newBmp;
            AppState.LoadedFilePath = path;
            picDec.Image = newBmp;
            txtFilePath.Text = Path.GetFileName(path);
            if (old != null && old != newBmp) old.Dispose();

            // 把解码推到下一轮消息循环；这样选中的图片能先重绘出来，
            // 用户看到的"正在工作"反馈先到位，不会以为 OFD 卡住。
            // 注：CF 3.5 没有 MethodInvoker，用现成的 EventHandler 委托。
            this.BeginInvoke(new EventHandler(DecodeNowAsync));
        }

        // 按最长边 maxSide 等比缩小。原图大才会缩，不超过就原样返回。
        // CF 3.5 没有"流式解码到指定尺寸"，这里只能先 new Bitmap 再 DrawImage —
        // 真正治标的办法是从源头（相机分辨率）就压住，见 DoScan。
        private static Bitmap LoadDownsampled(string path, int maxSide)
        {
            Bitmap src = new Bitmap(path);
            int w = src.Width, h = src.Height;
            int longest = w > h ? w : h;
            if (longest <= maxSide) return src;

            double s = (double)maxSide / longest;
            int nw = (int)(w * s); if (nw < 1) nw = 1;
            int nh = (int)(h * s); if (nh < 1) nh = 1;
            try
            {
                Bitmap small = new Bitmap(nw, nh);
                using (Graphics g = Graphics.FromImage(small))
                    g.DrawImage(src, new Rectangle(0, 0, nw, nh),
                                     new Rectangle(0, 0, w, h), GraphicsUnit.Pixel);
                src.Dispose();
                return small;
            }
            catch
            {
                // 缩小失败就退回原图，至少不让流程断
                return src;
            }
        }

        private void DecodeNowAsync(object sender, EventArgs e) { DecodeNow(); }

        private void DecodeNow()
        {
            if (AppState.LoadedBitmap == null) return;
            try
            {
                // 两段式：先快路径（不旋转、不"努力尝试"），多数情况秒出；
                // 没识别到再走严格模式补一刀。可避免在常见场景里白白等几分钟。
                BarcodeReader reader = new BarcodeReader();
                reader.AutoRotate = false;
                reader.Options.TryHarder = false;
                Result result = reader.Decode(AppState.LoadedBitmap);

                if (result == null)
                {
                    reader.AutoRotate = true;
                    reader.Options.TryHarder = true;
                    result = reader.Decode(AppState.LoadedBitmap);
                }

                if (result == null)
                {
                    lblFormat.Text = I18n.T("label.detectedFmt", I18n.T("fmt.unknown"));
                    txtResult.Text = "";
                    AppState.LastDecodedFormat = I18n.T("fmt.unknown");
                    AppState.LastDecodedText = "";
                    MessageBox.Show(I18n.T("msg.notRecognized"), I18n.T("msg.tip"));
                }
                else
                {
                    string fmt = result.BarcodeFormat.ToString();
                    lblFormat.Text = I18n.T("label.detectedFmt", fmt);
                    txtResult.Text = result.Text;
                    AppState.LastDecodedFormat = fmt;
                    AppState.LastDecodedText = result.Text;
                    OfferToOpenUrl(result.Text);
                }
                UpdateMenuStates();
            }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.T("msg.decFailed", ex.Message), I18n.T("msg.error"));
            }
        }

        // 解码后如果结果看着像链接，问一句要不要在浏览器打开。
        // 拒绝就保持原样停在结果区，用户随时可以再次手动操作。
        private void OfferToOpenUrl(string text)
        {
            if (!UrlHelper.LooksLikeUrl(text)) return;
            DialogResult r = MessageBox.Show(
                I18n.T("msg.openUrlPrompt", text),
                I18n.T("msg.tip"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
            if (r == DialogResult.Yes) UrlHelper.OpenUrl(text.Trim());
        }

        private void SaveText()
        {
            if (txtResult.Text == null || txtResult.Text.Length == 0)
            {
                MessageBox.Show(I18n.T("msg.noText"), I18n.T("msg.tip"));
                return;
            }
            try
            {
                string path = Path.Combine(AppPaths.GetOutputDir(),
                                           AppPaths.TimestampedName("decoded", "txt"));
                using (StreamWriter sw = new StreamWriter(path, false, Encoding.UTF8))
                {
                    sw.Write(txtResult.Text);
                }
                MessageBox.Show(I18n.T("msg.savedAt", path), I18n.T("msg.tip"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.T("msg.saveFailed", ex.Message), I18n.T("msg.error"));
            }
        }

        private void SwitchToGenerate()
        {
            if (AppSettings.Current != null)
            {
                AppSettings.Current.LastForm = "gen";
                AppSettings.Current.Save();
            }
            if (Program.GenInstance != null && !Program.GenInstance.IsDisposed) Program.GenInstance.Show();
            this.Hide();
        }

        private void Scan()
        {
            try { DoScan(); }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.T("msg.cameraUnavail", ex.Message), I18n.T("msg.error"));
            }
        }

        private void DoScan()
        {
            using (Microsoft.WindowsMobile.Forms.CameraCaptureDialog dlg
                = new Microsoft.WindowsMobile.Forms.CameraCaptureDialog())
            {
                dlg.Owner = this;
                dlg.Mode = Microsoft.WindowsMobile.Forms.CameraCaptureMode.Still;

                // 关键：把相机端的输出钉到 VGA + 低质量 JPEG。
                // 不然真机默认 5M 会让相机自身保存几分钟、回来再 OOM。
                dlg.StillQuality = Microsoft.WindowsMobile.Forms.CameraCaptureStillQuality.Low;
                try { dlg.Resolution = new System.Drawing.Size(640, 480); }
                catch { /* 个别设备不支持任意分辨率，至少 Quality.Low 还在生效 */ }

                dlg.DefaultFileName = "scan.jpg";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    LoadAndDecode(dlg.FileName);
                }
            }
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

        private void btnBrowse_Click(object sender, EventArgs e) { Browse(); }
        private void miSwitchToGen_Click(object sender, EventArgs e) { SwitchToGenerate(); }
        private void miSaveText_Click(object sender, EventArgs e) { SaveText(); }
        private void miLangEn_Click(object sender, EventArgs e) { SetLang(I18n.LangEn); }
        private void miLangZh_Click(object sender, EventArgs e) { SetLang(I18n.LangZh); }
        private void miExit_Click(object sender, EventArgs e) { Program.RequestExit(); }
        private void miScan_Click(object sender, EventArgs e) { Scan(); }
        private void miAbout_Click(object sender, EventArgs e) { UrlHelper.ShowAbout(); }
    }
}
