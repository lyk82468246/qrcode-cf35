namespace QRCode
{
    partial class DecForm
    {
        private System.ComponentModel.IContainer components = null;

        // 主菜单：左软键 = "菜单"，右软键 = "扫码"（直达）
        private System.Windows.Forms.MainMenu mainMenu1;
        private System.Windows.Forms.MenuItem lskMenu;
        private System.Windows.Forms.MenuItem miSwitchToGen;
        private System.Windows.Forms.MenuItem miSaveText;
        private System.Windows.Forms.MenuItem miSep1;
        private System.Windows.Forms.MenuItem miLang;
        private System.Windows.Forms.MenuItem miLangEn;
        private System.Windows.Forms.MenuItem miLangZh;
        private System.Windows.Forms.MenuItem miSep2;
        private System.Windows.Forms.MenuItem miAbout;
        private System.Windows.Forms.MenuItem miExit;
        private System.Windows.Forms.MenuItem miScan;

        private System.Windows.Forms.Label lblPath;
        private System.Windows.Forms.TextBox txtFilePath;
        private System.Windows.Forms.Button btnBrowse;
        private QRCode.ImageBox picDec;
        private System.Windows.Forms.Label lblFormat;
        private System.Windows.Forms.TextBox txtResult;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();

            this.mainMenu1 = new System.Windows.Forms.MainMenu();
            this.lskMenu = new System.Windows.Forms.MenuItem();
            this.miSwitchToGen = new System.Windows.Forms.MenuItem();
            this.miSaveText = new System.Windows.Forms.MenuItem();
            this.miSep1 = new System.Windows.Forms.MenuItem();
            this.miLang = new System.Windows.Forms.MenuItem();
            this.miLangEn = new System.Windows.Forms.MenuItem();
            this.miLangZh = new System.Windows.Forms.MenuItem();
            this.miSep2 = new System.Windows.Forms.MenuItem();
            this.miAbout = new System.Windows.Forms.MenuItem();
            this.miExit = new System.Windows.Forms.MenuItem();
            this.miScan = new System.Windows.Forms.MenuItem();

            this.lblPath = new System.Windows.Forms.Label();
            this.txtFilePath = new System.Windows.Forms.TextBox();
            this.btnBrowse = new System.Windows.Forms.Button();
            this.picDec = new QRCode.ImageBox();
            this.lblFormat = new System.Windows.Forms.Label();
            this.txtResult = new System.Windows.Forms.TextBox();

            // mainMenu1
            this.mainMenu1.MenuItems.Add(this.lskMenu);
            this.mainMenu1.MenuItems.Add(this.miScan);

            // lskMenu (LSK)
            this.lskMenu.Text = "Menu";
            this.lskMenu.MenuItems.Add(this.miSwitchToGen);
            this.lskMenu.MenuItems.Add(this.miSaveText);
            this.lskMenu.MenuItems.Add(this.miSep1);
            this.lskMenu.MenuItems.Add(this.miLang);
            this.lskMenu.MenuItems.Add(this.miAbout);
            this.lskMenu.MenuItems.Add(this.miSep2);
            this.lskMenu.MenuItems.Add(this.miExit);

            this.miSwitchToGen.Text = "Generate...";
            this.miSwitchToGen.Click += new System.EventHandler(this.miSwitchToGen_Click);

            this.miSaveText.Text = "Save Text";
            this.miSaveText.Enabled = false;
            this.miSaveText.Click += new System.EventHandler(this.miSaveText_Click);

            this.miSep1.Text = "-";

            this.miLang.Text = "Language";
            this.miLang.MenuItems.Add(this.miLangEn);
            this.miLang.MenuItems.Add(this.miLangZh);

            this.miLangEn.Text = "English";
            this.miLangEn.Click += new System.EventHandler(this.miLangEn_Click);

            this.miLangZh.Text = "Chinese";
            this.miLangZh.Click += new System.EventHandler(this.miLangZh_Click);

            this.miSep2.Text = "-";

            this.miAbout.Text = "About...";
            this.miAbout.Click += new System.EventHandler(this.miAbout_Click);

            this.miExit.Text = "Exit";
            this.miExit.Click += new System.EventHandler(this.miExit_Click);

            // miScan (RSK)
            this.miScan.Text = "Scan";
            this.miScan.Click += new System.EventHandler(this.miScan_Click);

            // lblPath
            this.lblPath.Location = new System.Drawing.Point(5, 8);
            this.lblPath.Size = new System.Drawing.Size(45, 18);
            this.lblPath.Text = "File:";

            // txtFilePath
            this.txtFilePath.Location = new System.Drawing.Point(50, 5);
            this.txtFilePath.Size = new System.Drawing.Size(130, 22);
            this.txtFilePath.ReadOnly = true;
            this.txtFilePath.Anchor = System.Windows.Forms.AnchorStyles.Top
                                    | System.Windows.Forms.AnchorStyles.Left
                                    | System.Windows.Forms.AnchorStyles.Right;

            // btnBrowse
            this.btnBrowse.Location = new System.Drawing.Point(184, 4);
            this.btnBrowse.Size = new System.Drawing.Size(46, 24);
            this.btnBrowse.Text = "Browse";
            this.btnBrowse.Anchor = System.Windows.Forms.AnchorStyles.Top
                                  | System.Windows.Forms.AnchorStyles.Right;
            this.btnBrowse.Click += new System.EventHandler(this.btnBrowse_Click);

            // picDec
            this.picDec.Location = new System.Drawing.Point(5, 32);
            this.picDec.Size = new System.Drawing.Size(225, 164);
            this.picDec.BackColor = System.Drawing.Color.White;
            this.picDec.Anchor = System.Windows.Forms.AnchorStyles.Top
                               | System.Windows.Forms.AnchorStyles.Bottom
                               | System.Windows.Forms.AnchorStyles.Left
                               | System.Windows.Forms.AnchorStyles.Right;

            // lblFormat
            this.lblFormat.Location = new System.Drawing.Point(5, 199);
            this.lblFormat.Size = new System.Drawing.Size(225, 16);
            this.lblFormat.Text = "Detected:";
            this.lblFormat.Anchor = System.Windows.Forms.AnchorStyles.Bottom
                                  | System.Windows.Forms.AnchorStyles.Left
                                  | System.Windows.Forms.AnchorStyles.Right;

            // txtResult
            this.txtResult.Location = new System.Drawing.Point(5, 218);
            this.txtResult.Size = new System.Drawing.Size(225, 45);
            this.txtResult.Multiline = true;
            this.txtResult.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtResult.ReadOnly = true;
            this.txtResult.Anchor = System.Windows.Forms.AnchorStyles.Bottom
                                  | System.Windows.Forms.AnchorStyles.Left
                                  | System.Windows.Forms.AnchorStyles.Right;

            // Form
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(240, 268);
            this.Controls.Add(this.lblPath);
            this.Controls.Add(this.txtFilePath);
            this.Controls.Add(this.btnBrowse);
            this.Controls.Add(this.picDec);
            this.Controls.Add(this.lblFormat);
            this.Controls.Add(this.txtResult);
            this.Menu = this.mainMenu1;
            this.Text = "QR Tool - Decode";
            this.AutoScroll = false;
            this.MinimizeBox = false;
        }

        #endregion
    }
}
