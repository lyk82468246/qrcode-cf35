namespace QRCode
{
    partial class GenForm
    {
        private System.ComponentModel.IContainer components = null;

        // 主菜单：左软键 = "菜单"（下拉），右软键 = "生成"（直达）
        private System.Windows.Forms.MainMenu mainMenu1;
        private System.Windows.Forms.MenuItem lskMenu;
        private System.Windows.Forms.MenuItem miSwitchToDec;
        private System.Windows.Forms.MenuItem miSave;
        private System.Windows.Forms.MenuItem miSep1;
        private System.Windows.Forms.MenuItem miLang;
        private System.Windows.Forms.MenuItem miLangEn;
        private System.Windows.Forms.MenuItem miLangZh;
        private System.Windows.Forms.MenuItem miSep2;
        private System.Windows.Forms.MenuItem miAbout;
        private System.Windows.Forms.MenuItem miExit;
        private System.Windows.Forms.MenuItem miGenerate;

        private System.Windows.Forms.Label lblGenType;
        private System.Windows.Forms.ComboBox cmbFormat;
        private System.Windows.Forms.TextBox txtGenInput;
        private QRCode.ImageBox picGen;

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
            this.miSwitchToDec = new System.Windows.Forms.MenuItem();
            this.miSave = new System.Windows.Forms.MenuItem();
            this.miSep1 = new System.Windows.Forms.MenuItem();
            this.miLang = new System.Windows.Forms.MenuItem();
            this.miLangEn = new System.Windows.Forms.MenuItem();
            this.miLangZh = new System.Windows.Forms.MenuItem();
            this.miSep2 = new System.Windows.Forms.MenuItem();
            this.miAbout = new System.Windows.Forms.MenuItem();
            this.miExit = new System.Windows.Forms.MenuItem();
            this.miGenerate = new System.Windows.Forms.MenuItem();

            this.lblGenType = new System.Windows.Forms.Label();
            this.cmbFormat = new System.Windows.Forms.ComboBox();
            this.txtGenInput = new System.Windows.Forms.TextBox();
            this.picGen = new QRCode.ImageBox();

            // mainMenu1
            this.mainMenu1.MenuItems.Add(this.lskMenu);
            this.mainMenu1.MenuItems.Add(this.miGenerate);

            // lskMenu (LSK)
            this.lskMenu.Text = "Menu";
            this.lskMenu.MenuItems.Add(this.miSwitchToDec);
            this.lskMenu.MenuItems.Add(this.miSave);
            this.lskMenu.MenuItems.Add(this.miSep1);
            this.lskMenu.MenuItems.Add(this.miLang);
            this.lskMenu.MenuItems.Add(this.miAbout);
            this.lskMenu.MenuItems.Add(this.miSep2);
            this.lskMenu.MenuItems.Add(this.miExit);

            this.miSwitchToDec.Text = "Decode...";
            this.miSwitchToDec.Click += new System.EventHandler(this.miSwitchToDec_Click);

            this.miSave.Text = "Save Image";
            this.miSave.Enabled = false;
            this.miSave.Click += new System.EventHandler(this.miSave_Click);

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

            // miGenerate (RSK)
            this.miGenerate.Text = "Generate";
            this.miGenerate.Click += new System.EventHandler(this.miGenerate_Click);

            // lblGenType
            this.lblGenType.Location = new System.Drawing.Point(5, 8);
            this.lblGenType.Size = new System.Drawing.Size(45, 18);
            this.lblGenType.Text = "Type:";

            // cmbFormat
            this.cmbFormat.Location = new System.Drawing.Point(50, 5);
            this.cmbFormat.Size = new System.Drawing.Size(180, 22);
            this.cmbFormat.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbFormat.Anchor = System.Windows.Forms.AnchorStyles.Top
                                  | System.Windows.Forms.AnchorStyles.Left
                                  | System.Windows.Forms.AnchorStyles.Right;

            // txtGenInput
            this.txtGenInput.Location = new System.Drawing.Point(5, 32);
            this.txtGenInput.Size = new System.Drawing.Size(225, 45);
            this.txtGenInput.Multiline = true;
            this.txtGenInput.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtGenInput.Anchor = System.Windows.Forms.AnchorStyles.Top
                                    | System.Windows.Forms.AnchorStyles.Left
                                    | System.Windows.Forms.AnchorStyles.Right;

            // picGen
            this.picGen.Location = new System.Drawing.Point(5, 82);
            this.picGen.Size = new System.Drawing.Size(225, 181);
            this.picGen.BackColor = System.Drawing.Color.White;
            this.picGen.Anchor = System.Windows.Forms.AnchorStyles.Top
                               | System.Windows.Forms.AnchorStyles.Bottom
                               | System.Windows.Forms.AnchorStyles.Left
                               | System.Windows.Forms.AnchorStyles.Right;

            // Form
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(240, 268);
            this.Controls.Add(this.lblGenType);
            this.Controls.Add(this.cmbFormat);
            this.Controls.Add(this.txtGenInput);
            this.Controls.Add(this.picGen);
            this.Menu = this.mainMenu1;
            this.Text = "QR Tool - Generate";
            this.AutoScroll = false;
            this.MinimizeBox = false;
        }

        #endregion
    }
}
