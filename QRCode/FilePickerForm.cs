using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace QRCode
{
    /// <summary>
    /// Built-in zero-commdlg.dll file picker fallback for Windows Mobile 5.0 Standard (Smartphone)
    /// and stripped Windows CE 5.0 ROMs where \Windows\commdlg.dll is unavailable.
    /// Supports both touch and D-Pad / keypad navigation.
    /// </summary>
    internal sealed class FilePickerForm : Form
    {
        private sealed class EntryItem
        {
            public string Label;
            public string FullPath;
            public bool IsDirectory;
            public EntryItem(string label, string fullPath, bool isDir)
            {
                Label = label;
                FullPath = fullPath;
                IsDirectory = isDir;
            }
            public override string ToString() { return Label; }
        }

        private Label _lblDir;
        private ListBox _list;
        private CheckBox _chkAll;
        private Button _btnUp;
        private Button _btnOpen;
        private Button _btnCancel;
        private MainMenu _menu;
        private MenuItem _miOpen;
        private MenuItem _miCancel;

        private string _currentDir;
        private string _selectedPath;
        private bool _layoutReady;

        private static readonly string[] ImageExts = new string[]
        {
            ".png", ".jpg", ".jpeg", ".bmp", ".gif"
        };

        public string SelectedPath { get { return _selectedPath; } }

        public FilePickerForm(string initialDir)
        {
            InitUi();
            try { this.Bounds = Screen.PrimaryScreen.WorkingArea; }
            catch { }

            _currentDir = ResolveInitialDir(initialDir);
            _layoutReady = true;
            Relayout();
            LoadDirectory(_currentDir);
        }

        private void InitUi()
        {
            this.Text = I18n.T("picker.title");
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.MinimizeBox = false;
            this.KeyPreview = true;

            _menu = new MainMenu();
            _miOpen = new MenuItem();
            _miOpen.Text = I18n.T("picker.open");
            _miOpen.Click += new EventHandler(OnOpenClick);
            _miCancel = new MenuItem();
            _miCancel.Text = I18n.T("picker.cancel");
            _miCancel.Click += new EventHandler(OnCancelClick);
            _menu.MenuItems.Add(_miOpen);
            _menu.MenuItems.Add(_miCancel);
            this.Menu = _menu;

            _lblDir = new Label();
            _list = new ListBox();
            _list.KeyDown += new KeyEventHandler(OnListKeyDown);
            _list.SelectedIndexChanged += new EventHandler(OnSelectionChanged);

            _chkAll = new CheckBox();
            _chkAll.Text = I18n.T("picker.allFiles");
            _chkAll.CheckStateChanged += new EventHandler(OnAllChanged);

            _btnUp = new Button();
            _btnUp.Text = I18n.T("picker.up");
            _btnUp.Click += new EventHandler(OnUpClick);

            _btnOpen = new Button();
            _btnOpen.Text = I18n.T("picker.open");
            _btnOpen.Click += new EventHandler(OnOpenClick);

            _btnCancel = new Button();
            _btnCancel.Text = I18n.T("picker.cancel");
            _btnCancel.Click += new EventHandler(OnCancelClick);

            this.Controls.Add(_lblDir);
            this.Controls.Add(_list);
            this.Controls.Add(_chkAll);
            this.Controls.Add(_btnUp);
            this.Controls.Add(_btnOpen);
            this.Controls.Add(_btnCancel);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_layoutReady) Relayout();
        }

        private void Relayout()
        {
            int cw = this.ClientSize.Width;
            int ch = this.ClientSize.Height;
            if (cw < 32 || ch < 32) return;

            float scale = 1f;
            try { using (Graphics g = this.CreateGraphics()) scale = g.DpiX / 96f; }
            catch { }
            if (scale < 0.5f) scale = 1f;
            // 131 DPI narrow-screen clamp (WM5 Standard 240x320)
            float effScale = (cw <= 240 && scale > 1.05f) ? 1.05f : scale;

            int pad = (int)(4 * effScale);
            int rowH = (int)(24 * effScale);
            int lblH = (int)(18 * effScale);

            _lblDir.Bounds = new Rectangle(pad, pad, cw - 2 * pad, lblH);

            int bottomY = ch - pad - rowH;
            int btnW = (cw - 4 * pad) / 3;
            if (btnW < 40) btnW = 40;
            _btnUp.Bounds = new Rectangle(pad, bottomY, btnW, rowH);
            _btnOpen.Bounds = new Rectangle(pad + btnW + pad, bottomY, btnW, rowH);
            _btnCancel.Bounds = new Rectangle(cw - pad - btnW, bottomY, btnW, rowH);

            int chkY = bottomY - pad - lblH;
            _chkAll.Bounds = new Rectangle(pad, chkY, cw - 2 * pad, lblH);

            int listY = pad + lblH + pad;
            int listH = chkY - pad - listY;
            if (listH < 40) listH = 40;
            _list.Bounds = new Rectangle(pad, listY, cw - 2 * pad, listH);
        }

        private static string ResolveInitialDir(string initialDir)
        {
            if (!string.IsNullOrEmpty(initialDir) && Directory.Exists(initialDir))
                return initialDir;
            try
            {
                string personal = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
                if (!string.IsNullOrEmpty(personal) && Directory.Exists(personal))
                    return personal;
            }
            catch { }
            if (Directory.Exists("\\My Documents")) return "\\My Documents";
            if (Directory.Exists("\\Storage Card")) return "\\Storage Card";
            return "\\";
        }

        private static bool IsImageFile(string path)
        {
            string ext = Path.GetExtension(path);
            if (string.IsNullOrEmpty(ext)) return false;
            string lower = ext.ToLower();
            for (int i = 0; i < ImageExts.Length; i++)
            {
                if (ImageExts[i] == lower) return true;
            }
            return false;
        }

        private void LoadDirectory(string dir)
        {
            _currentDir = dir;
            _lblDir.Text = dir;
            _list.BeginUpdate();
            try
            {
                _list.Items.Clear();
                string parent = GetParentDir(dir);
                if (!string.IsNullOrEmpty(parent))
                {
                    _list.Items.Add(new EntryItem("[..]", parent, true));
                }

                try
                {
                    string[] subDirs = Directory.GetDirectories(dir);
                    Array.Sort(subDirs, StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < subDirs.Length; i++)
                    {
                        string name = Path.GetFileName(subDirs[i]);
                        if (string.IsNullOrEmpty(name)) name = subDirs[i];
                        _list.Items.Add(new EntryItem("[" + name + "]", subDirs[i], true));
                    }
                }
                catch (Exception ex)
                {
                    DiagLog.Error("FilePickerForm.GetDirectories " + dir, ex);
                }

                try
                {
                    string[] files = Directory.GetFiles(dir);
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                    bool showAll = _chkAll.Checked;
                    List<EntryItem> entries = new List<EntryItem>();
                    for (int i = 0; i < files.Length; i++)
                    {
                        if (!showAll && !IsImageFile(files[i])) continue;
                        string name = Path.GetFileName(files[i]);
                        entries.Add(new EntryItem(name, files[i], false));
                    }
                    for (int i = 0; i < entries.Count; i++)
                        _list.Items.Add(entries[i]);
                }
                catch (Exception ex)
                {
                    DiagLog.Error("FilePickerForm.GetFiles " + dir, ex);
                }

                if (_list.Items.Count > 0) _list.SelectedIndex = 0;
            }
            finally
            {
                _list.EndUpdate();
            }
        }

        private static string GetParentDir(string dir)
        {
            if (string.IsNullOrEmpty(dir) || dir == "\\") return null;
            string trimmed = dir.TrimEnd('\\');
            if (trimmed.Length == 0) return null;
            if (trimmed.Length == 2 && trimmed[1] == ':') return null;
            int idx = trimmed.LastIndexOf('\\');
            if (idx > 0)
            {
                string parent = trimmed.Substring(0, idx);
                if (parent.Length == 2 && parent[1] == ':') parent += "\\";
                return parent;
            }
            if (idx == 0) return "\\";
            return null;
        }

        private void ActivateSelected()
        {
            EntryItem item = _list.SelectedItem as EntryItem;
            if (item == null) return;
            if (item.IsDirectory)
            {
                LoadDirectory(item.FullPath);
            }
            else
            {
                _selectedPath = item.FullPath;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
        }

        private void OnOpenClick(object sender, EventArgs e) { ActivateSelected(); }

        private void OnUpClick(object sender, EventArgs e)
        {
            string parent = GetParentDir(_currentDir);
            if (!string.IsNullOrEmpty(parent)) LoadDirectory(parent);
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void OnAllChanged(object sender, EventArgs e)
        {
            LoadDirectory(_currentDir);
        }

        private void OnSelectionChanged(object sender, EventArgs e)
        {
            _btnOpen.Enabled = (_list.SelectedItem != null);
        }

        private void OnListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                ActivateSelected();
            }
            else if (e.KeyCode == Keys.Back)
            {
                e.Handled = true;
                OnUpClick(sender, EventArgs.Empty);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                OnCancelClick(sender, EventArgs.Empty);
            }
        }
    }
}
