using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace LolMinimapMirror
{
    public class SettingsForm : Form
    {
        private readonly AppSettings _settings;
        private MirrorForm _mirror;
        private bool _loading;
        private bool _reallyQuit;

        private ComboBox _cmbSource, _cmbTarget;
        private NumericUpDown _numFps;
        private CheckBox _chkOnTop, _chkSmooth, _chkMinTray, _chkCloseTray;
        private Button _btnCrop, _btnOpen, _btnClose, _btnFolder;
        private Label _lblRegion;
        private NotifyIcon _tray;

        public SettingsForm(AppSettings settings)
        {
            _settings = settings;
            BuildUi();
            BuildTray();
            LoadValues();
            UpdateButtons();
        }

        private void BuildUi()
        {
            Text = "LoL Minimap Mirror";
            BackColor = Color.FromArgb(14, 18, 26);
            ForeColor = Color.FromArgb(230, 237, 246);
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 470);

            var ic = AppIcon.Get();
            if (ic != null) Icon = ic;

            var tabs = new TabControl { Left = 12, Top = 12, Width = 396, Height = 446 };
            var tabMain = new TabPage("Main") { BackColor = Color.FromArgb(14, 18, 26) };
            var tabPerf = new TabPage("Display & Performance") { BackColor = Color.FromArgb(14, 18, 26) };
            tabs.Controls.Add(tabMain);
            tabs.Controls.Add(tabPerf);
            Controls.Add(tabs);

            BuildMainTab(tabMain);
            BuildPerfTab(tabPerf);
        }

        private void BuildMainTab(TabPage tab)
        {
            var gMon = new GroupBox { Text = "Monitors", Left = 12, Top = 12, Width = 360, Height = 96,
                ForeColor = Color.FromArgb(139, 155, 180) };
            AddLabel(gMon, "League monitor (capture)", 12, 29);
            _cmbSource = AddCombo(gMon, 170, 26, 176);
            AddLabel(gMon, "Mirror monitor (display)", 12, 63);
            _cmbTarget = AddCombo(gMon, 170, 60, 176);
            tab.Controls.Add(gMon);

            var gCrop = new GroupBox { Text = "Minimap crop", Left = 12, Top = 118, Width = 360, Height = 110,
                ForeColor = Color.FromArgb(139, 155, 180) };
            _btnCrop = MakeButton("Crop visually...", 12, 26, 336, 30, accent: true);
            _btnCrop.Click += OnCrop;
            gCrop.Controls.Add(_btnCrop);
            _lblRegion = new Label { Left = 12, Top = 64, Width = 336, Height = 36,
                ForeColor = Color.FromArgb(200, 210, 224), Text = "Current crop: -" };
            gCrop.Controls.Add(_lblRegion);
            tab.Controls.Add(gCrop);

            _btnOpen = MakeButton("Open Mirror", 12, 240, 175, 36, accent: true);
            _btnOpen.Parent = tab;
            _btnOpen.Click += (s, e) => OpenMirror();

            _btnClose = MakeButton("Close Mirror", 197, 240, 175, 36);
            _btnClose.Parent = tab;
            _btnClose.Click += (s, e) => CloseMirror();

            _btnFolder = MakeButton("Open settings file location", 12, 284, 360, 30);
            _btnFolder.Parent = tab;
            _btnFolder.Click += (s, e) => OpenSettingsFolder();

            var gTray = new GroupBox { Text = "Tray behavior", Left = 12, Top = 326, Width = 360, Height = 72,
                ForeColor = Color.FromArgb(139, 155, 180), Parent = tab };
            _chkMinTray = new CheckBox { Text = "Minimize to tray", Left = 12, Top = 30, Width = 170, Height = 22,
                ForeColor = Color.FromArgb(220, 228, 240), Parent = gTray };
            _chkMinTray.CheckedChanged += OnChanged;
            _chkCloseTray = new CheckBox { Text = "Close to tray", Left = 190, Top = 30, Width = 160, Height = 22,
                ForeColor = Color.FromArgb(220, 228, 240), Parent = gTray };
            _chkCloseTray.CheckedChanged += OnChanged;
        }

        private void BuildPerfTab(TabPage tab)
        {
            var g = new GroupBox { Text = "Display & performance", Left = 12, Top = 12, Width = 360, Height = 150,
                ForeColor = Color.FromArgb(139, 155, 180) };
            AddLabel(g, "Frame rate cap (fps)", 12, 32);
            _numFps = new NumericUpDown { Left = 250, Top = 28, Width = 96, Minimum = 5, Maximum = 60,
                BackColor = Color.FromArgb(20, 26, 36), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _numFps.ValueChanged += OnChanged;
            g.Controls.Add(_numFps);

            _chkOnTop = new CheckBox { Text = "Keep mirror always on top", Left = 12, Top = 70, Width = 330, Height = 22,
                ForeColor = Color.FromArgb(220, 228, 240) };
            _chkOnTop.CheckedChanged += OnChanged;
            g.Controls.Add(_chkOnTop);

            _chkSmooth = new CheckBox { Text = "Smooth scaling (softer, less crisp)", Left = 12, Top = 100, Width = 330, Height = 22,
                ForeColor = Color.FromArgb(220, 228, 240) };
            _chkSmooth.CheckedChanged += OnChanged;
            g.Controls.Add(_chkSmooth);

            tab.Controls.Add(g);
        }

        // ---- UI helpers ----
        private Button MakeButton(string text, int left, int top, int width, int height, bool accent = false)
        {
            var b = new Button { Text = text, Left = left, Top = top, Width = width, Height = height,
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = accent ? Color.FromArgb(79, 140, 255) : Color.FromArgb(45, 55, 72) };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private ComboBox AddCombo(Control parent, int left, int top, int width)
        {
            var c = new ComboBox { Left = left, Top = top, Width = width, DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(20, 26, 36), ForeColor = Color.White };
            c.SelectedIndexChanged += OnChanged;
            parent.Controls.Add(c);
            return c;
        }

        private Label AddLabel(Control parent, string text, int left, int top)
        {
            var l = new Label { Text = text, Left = left, Top = top, Width = 160, Height = 20,
                ForeColor = Color.FromArgb(200, 210, 224) };
            parent.Controls.Add(l);
            return l;
        }

        // ---- tray ----
        private void BuildTray()
        {
            _tray = new NotifyIcon
            {
                Icon = AppIcon.Get() ?? SystemIcons.Application,
                Text = "LoL Minimap Mirror",
                Visible = false
            };
            var menu = new ContextMenuStrip();
            menu.Items.Add("Show settings", null, (s, e) => RestoreFromTray());
            menu.Items.Add("Close mirror", null, (s, e) => { CloseMirror(); RestoreFromTray(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Quit", null, (s, e) => { _reallyQuit = true; _tray.Visible = false; Application.Exit(); });
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += (s, e) => RestoreFromTray();
        }

        // ---- load / collect ----
        private void LoadValues()
        {
            _loading = true;
            _cmbSource.Items.Clear();
            _cmbTarget.Items.Clear();
            var screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                string lbl = $"Display {i + 1} - {screens[i].Bounds.Width}x{screens[i].Bounds.Height}" +
                             (screens[i].Primary ? " (Primary)" : "");
                _cmbSource.Items.Add(lbl);
                _cmbTarget.Items.Add(lbl);
            }
            _cmbSource.SelectedIndex = Clamp(_settings.SourceMonitor, 0, screens.Length - 1);
            _cmbTarget.SelectedIndex = Clamp(_settings.TargetMonitor, 0, screens.Length - 1);

            _numFps.Value = Clamp(_settings.Fps, 5, 60);
            _chkOnTop.Checked = _settings.AlwaysOnTop;
            _chkSmooth.Checked = _settings.Smooth;
            _chkMinTray.Checked = _settings.MinimizeToTray;
            _chkCloseTray.Checked = _settings.CloseToTray;

            UpdateRegionLabel();
            _loading = false;
        }

        private void UpdateRegionLabel()
        {
            _lblRegion.Text = $"Current crop: {_settings.RegionW} x {_settings.RegionH} px\n" +
                              $"at ({_settings.RegionX}, {_settings.RegionY}) on selected monitor";
        }

        private void OnChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            Collect();
            _settings.Save();
            if (_mirror != null && !_mirror.IsDisposed) _mirror.ApplySettings();
        }

        private void Collect()
        {
            _settings.SourceMonitor = _cmbSource.SelectedIndex;
            _settings.TargetMonitor = _cmbTarget.SelectedIndex;
            _settings.Fps = (int)_numFps.Value;
            _settings.AlwaysOnTop = _chkOnTop.Checked;
            _settings.Smooth = _chkSmooth.Checked;
            _settings.MinimizeToTray = _chkMinTray.Checked;
            _settings.CloseToTray = _chkCloseTray.Checked;
        }

        private void OnCrop(object sender, EventArgs e)
        {
            Collect();
            using (var crop = new CropForm(_settings.SourceMonitor, _settings))
            {
                if (crop.ShowDialog(this) == DialogResult.OK)
                {
                    var r = crop.ResultRegion;
                    _settings.RegionX = Math.Max(0, r.X);
                    _settings.RegionY = Math.Max(0, r.Y);
                    _settings.RegionW = Math.Max(1, r.Width);
                    _settings.RegionH = Math.Max(1, r.Height);
                    _settings.Save();
                    UpdateRegionLabel();
                    if (_mirror != null && !_mirror.IsDisposed)
                    {
                        _mirror.ApplySettings();
                        _mirror.SnapToRegionSize();
                    }
                }
            }
        }

        private void OpenSettingsFolder()
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = AppSettings.DirectoryPath, UseShellExecute = true });
            }
            catch { /* ignore */ }
        }

        // ---- mirror lifecycle ----
        private void OpenMirror()
        {
            if (_mirror != null && !_mirror.IsDisposed)
            {
                _mirror.Activate();
                return;
            }
            _mirror = new MirrorForm(_settings);
            _mirror.OpenSettingsRequested += RestoreFromTray;
            _mirror.FormClosed += (s, e) =>
            {
                _mirror = null;
                UpdateButtons();
                if (!Visible) RestoreFromTray();
            };
            _mirror.Show();
            _mirror.SnapToRegionSize();
            UpdateButtons();
            MinimizeToTray();
        }

        private void CloseMirror()
        {
            if (_mirror != null && !_mirror.IsDisposed) _mirror.Close();
            _mirror = null;
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool open = _mirror != null && !_mirror.IsDisposed;
            _btnOpen.Enabled = !open;
            _btnClose.Enabled = open;
            // Keep text readable in both states.
            _btnOpen.ForeColor = Color.White;
            _btnClose.ForeColor = Color.White;
            _btnClose.BackColor = open ? Color.FromArgb(176, 64, 72) : Color.FromArgb(60, 46, 52);
        }

        private void MinimizeToTray()
        {
            _tray.Visible = true;
            Hide();
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
            _tray.Visible = false;
        }

        // Manual minimize -> tray (when enabled).
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && _settings.MinimizeToTray && Visible)
            {
                MinimizeToTray();
            }
        }

        private static int Clamp(int v, int min, int max) => Math.Max(min, Math.Min(max, v));

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Close (X) -> tray, unless the user chose Quit or Windows is shutting down.
            if (!_reallyQuit && _settings.CloseToTray && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                MinimizeToTray();
                return;
            }

            Collect();
            _settings.Save();
            if (_mirror != null && !_mirror.IsDisposed) _mirror.Close();
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            base.OnFormClosing(e);
        }
    }
}
