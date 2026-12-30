using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace QRCode
{
    public partial class DecForm : Form
    {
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

        // 不依赖设计期的 (240,268)，按当前 ClientSize + DPI 计算；
        // 兼顾 131 DPI 窄屏（WM5 Standard 240x320）与横屏（480x272 / 320x240 / 800x480）左右分栏。
        private void RelayoutControls()
        {
            int cw = this.ClientSize.Width;
            int ch = this.ClientSize.Height;
            if (cw < 32 || ch < 32) return;

            float scale = 1f;
            try { using (Graphics g = this.CreateGraphics()) scale = g.DpiX / 96f; }
            catch { }
            if (scale < 0.5f) scale = 1f;
            float effScale = (cw <= 240 && scale > 1.05f) ? 1.05f : scale;

            int pad = (int)(5 * effScale);
            int rowH = (int)(26 * effScale);
            int labelW = (int)(42 * effScale);
            int btnW = (int)(56 * effScale);
            int detectedH = (int)(20 * effScale);
            int textPad = (int)(4 * effScale);

            bool landscape = (cw > ch * 115 / 100);
            if (landscape)
            {
                int leftW = (cw - 3 * pad) * 48 / 100;
                if (leftW < 80) leftW = 80;
                int rightX = pad + leftW + pad;
                int rightW = cw - pad - rightX;
                if (rightW < 100) rightW = 100;

                // 左栏：全高图片预览
                picDec.Bounds = new Rectangle(pad, pad, leftW, ch - 2 * pad);

                // 右栏顶部：File: [path] [Browse]
                int ry = pad;
                lblPath.Bounds = new Rectangle(rightX, ry + textPad, labelW, rowH);
                btnBrowse.Bounds = new Rectangle(cw - pad - btnW, ry, btnW, rowH);
                int rPathX = rightX + labelW + pad;
                int rPathW = btnBrowse.Left - pad - rPathX;
                if (rPathW < 30) rPathW = 30;
                txtFilePath.Bounds = new Rectangle(rPathX, ry, rPathW, rowH);

                // 右栏中部：识别类型
                ry += rowH + pad;
                lblFormat.Bounds = new Rectangle(rightX, ry, rightW, detectedH);

                // 右栏底部：多行结果占满剩余高度
                ry += detectedH + pad;
                int rResH = ch - pad - ry;
                if (rResH < rowH) rResH = rowH;
                txtResult.Bounds = new Rectangle(rightX, ry, rightW, rResH);
                return;
            }

            int resultH = rowH * 3;
            if (resultH > ch / 3) resultH = Math.Max(rowH * 2, ch / 3);

            // 竖屏顶部：File: [path] [Browse]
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
                        AppState.LoadedBitmap = BarcodeService.LoadDownsampled(AppState.LoadedFilePath, BarcodeService.MaxDecodeSide);
                }
                catch (Exception ex)
                {
                    DiagLog.Error("DecForm.ApplyState reload", ex);
                }
            }
            if (AppState.LoadedBitmap != null) picDec.Image = AppState.LoadedBitmap;
            if (AppState.LastDecodedText != null) txtResult.Text = AppState.LastDecodedText;
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (AppSettings.Current != null) AppSettings.Current.Save();
            if (!Program.ExitRequested)
            {
                e.Cancel = true;
                Program.RequestExit();
                return;
            }
            I18n.LanguageChanged -= new EventHandler(OnLanguageChanged);
            base.OnClosing(e);
        }

        private void UpdateMenuStates()
        {
            miSaveText.Enabled = (txtResult.Text != null && txtResult.Text.Length > 0);
        }

        private void Browse()
        {
            // WM5 Standard 与部分精简 WinCE 5.0 ROM 缺少 \Windows\commdlg.dll，
            // 自动切到内置免 commdlg 文件浏览器；WM6 Pro 与桌面优先用系统 OpenFileDialog。
            if (Environment.OSVersion.Platform == PlatformID.WinCE
                && !File.Exists("\\Windows\\commdlg.dll"))
            {
                DiagLog.Info("commdlg.dll absent; using built-in FilePickerForm");
                BrowseBuiltIn();
                return;
            }

            try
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
            catch (Exception ex)
            {
                DiagLog.Error("OpenFileDialog failed; falling back to FilePickerForm", ex);
                BrowseBuiltIn();
            }
        }

        private void BrowseBuiltIn()
        {
            string initDir = null;
            if (!string.IsNullOrEmpty(AppState.LoadedFilePath))
            {
                try { initDir = Path.GetDirectoryName(AppState.LoadedFilePath); }
                catch { }
            }
            using (FilePickerForm picker = new FilePickerForm(initDir))
            {
                if (picker.ShowDialog() == DialogResult.OK
                    && !string.IsNullOrEmpty(picker.SelectedPath)
                    && File.Exists(picker.SelectedPath))
                {
                    LoadAndDecode(picker.SelectedPath);
                }
            }
        }

        private void LoadAndDecode(string path)
        {
            // 32 MB Slot-0 内存护栏：加载新图前先释放旧位图，避免两张位图同时驻留导致 OOM。
            picDec.Image = null;
            AppState.ClearLoadedBitmap();

            Bitmap newBmp;
            try
            {
                newBmp = BarcodeService.LoadDownsampled(path, BarcodeService.MaxDecodeSide);
            }
            catch (Exception ex)
            {
                DiagLog.Error("DecForm.LoadAndDecode", ex);
                MessageBox.Show(I18n.T("msg.loadFailed", ex.Message), I18n.T("msg.error"));
                return;
            }

            AppState.LoadedBitmap = newBmp;
            AppState.LoadedFilePath = path;
            picDec.Image = newBmp;
            txtFilePath.Text = Path.GetFileName(path);

            // 把解码推到下一轮消息循环；这样选中的图片能先重绘出来，
            // 用户看到的"正在工作"反馈先到位，不会以为 OFD 卡住。
            // 注：CF 3.5 没有 MethodInvoker，用现成的 EventHandler 委托。
            this.BeginInvoke(new EventHandler(DecodeNowAsync));
        }

        private void DecodeNowAsync(object sender, EventArgs e) { DecodeNow(); }

        private void DecodeNow()
        {
            if (AppState.LoadedBitmap == null) return;
            try
            {
                DecodeOutcome outcome = BarcodeService.DecodeTwoStage(AppState.LoadedBitmap);

                if (!outcome.Success)
                {
                    lblFormat.Text = I18n.T("label.detectedFmt", I18n.T("fmt.unknown"));
                    txtResult.Text = "";
                    AppState.LastDecodedFormat = I18n.T("fmt.unknown");
                    AppState.LastDecodedText = "";
                    if (AppSettings.Current != null) AppSettings.Current.Save();
                    MessageBox.Show(I18n.T("msg.notRecognized"), I18n.T("msg.tip"));
                }
                else
                {
                    string fmt = outcome.Format.ToString();
                    lblFormat.Text = I18n.T("label.detectedFmt", fmt);
                    txtResult.Text = outcome.Text;
                    AppState.LastDecodedFormat = fmt;
                    AppState.LastDecodedText = outcome.Text;
                    if (AppSettings.Current != null) AppSettings.Current.Save();
                    OfferToOpenUrl(outcome.Text);
                }
                UpdateMenuStates();
            }
            catch (Exception ex)
            {
                DiagLog.Error("DecForm.DecodeNow", ex);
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
                if (!StorageGuard.HasEnoughSpace(path, StorageGuard.MinMediaFreeBytes))
                {
                    MessageBox.Show(I18n.T("msg.diskFull"), I18n.T("msg.error"));
                    return;
                }
                StorageGuard.WriteAllTextAtomic(path, txtResult.Text);
                DiagLog.Info("Saved text: " + path);
                MessageBox.Show(I18n.T("msg.savedAt", path), I18n.T("msg.tip"));
            }
            catch (Exception ex)
            {
                DiagLog.Error("DecForm.SaveText", ex);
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
                DiagLog.Error("DecForm.Scan", ex);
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
                catch (Exception ex)
                {
                    DiagLog.Warn("CameraCaptureDialog.Resolution unsupported: " + ex.Message);
                }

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
