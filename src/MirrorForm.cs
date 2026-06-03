using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LolMinimapMirror
{
    // Borderless window that shows the cropped minimap. Resizing is locked to the
    // crop's aspect ratio so the map never distorts; fullscreen letterboxes the
    // map as a centered square.
    public class MirrorForm : Form
    {
        private readonly AppSettings _settings;
        private readonly Timer _timer = new Timer();
        private Bitmap _frame;
        private Rectangle _restoreBounds;
        private bool _fullscreen;
        private Button _btnMenu;

        // Raised when the user clicks the small Settings button on the mirror.
        public event Action OpenSettingsRequested;

        // Win32 message + hit-test constants.
        private const int WM_SIZING = 0x0214;
        private const int WM_NCHITTEST = 0x0084;
        private const int WM_NCLBUTTONDBLCLK = 0x00A3;
        private const int HTCLIENT = 1, HTCAPTION = 2;
        private const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13,
                          HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;
        private const int WMSZ_LEFT = 1, WMSZ_RIGHT = 2, WMSZ_TOP = 3, WMSZ_TOPLEFT = 4,
                          WMSZ_TOPRIGHT = 5, WMSZ_BOTTOM = 6, WMSZ_BOTTOMLEFT = 7, WMSZ_BOTTOMRIGHT = 8;
        private const int EDGE = 7; // resize border thickness in px

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        public MirrorForm(AppSettings settings)
        {
            _settings = settings;

            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.Black;
            Text = "Minimap Mirror";
            var ic = AppIcon.Get();
            if (ic != null) Icon = ic;
            ShowInTaskbar = true;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            StartPosition = FormStartPosition.Manual;
            if (_settings.HasMirrorBounds)
            {
                Bounds = new Rectangle(_settings.MirrorX, _settings.MirrorY,
                                       Math.Max(80, _settings.MirrorW), Math.Max(80, _settings.MirrorH));
            }
            else
            {
                var target = ScreenCapturer.MonitorBounds(_settings.TargetMonitor);
                Bounds = new Rectangle(target.Left + 60, target.Top + 60,
                                       Math.Max(80, _settings.RegionW), Math.Max(80, _settings.RegionH));
            }

            TopMost = _settings.AlwaysOnTop;

            _timer.Interval = Math.Max(15, 1000 / Math.Max(1, _settings.Fps));
            _timer.Tick += (s, e) => CaptureTick();
            _timer.Start();

            KeyDown += OnKeyDown;

            _btnMenu = new Button
            {
                Text = "Settings",
                Left = 2,
                Top = 2,
                Width = 60,
                Height = 20,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(20, 26, 36),
                ForeColor = Color.FromArgb(205, 215, 228),
                Font = new Font("Segoe UI", 7.5f),
                TabStop = false,
                Cursor = Cursors.Hand
            };
            _btnMenu.FlatAppearance.BorderColor = Color.FromArgb(70, 82, 100);
            _btnMenu.FlatAppearance.BorderSize = 1;
            _btnMenu.Click += (s, e) => OpenSettingsRequested?.Invoke();
            Controls.Add(_btnMenu);
            _btnMenu.BringToFront();

            if (_settings.MirrorFullscreen) EnterFullscreen();
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && _fullscreen) ExitFullscreen();
            else if (e.KeyCode == Keys.F11) ToggleFullscreen();
        }

        // Called by the settings window whenever values change.
        public void ApplySettings()
        {
            TopMost = _settings.AlwaysOnTop;
            _timer.Interval = Math.Max(15, 1000 / Math.Max(1, _settings.Fps));
            Invalidate();
        }

        // Resize the window so the crop is flush to the sides (then redraw).
        public void SnapToRegionSize()
        {
            if (_fullscreen) return;
            double aspect = Aspect();
            // Keep current width, derive height from aspect for a clean fit.
            int w = Math.Max(120, ClientSize.Width);
            int h = (int)Math.Round(w / aspect);
            ClientSize = new Size(w, h);
            Invalidate();
        }

        private double Aspect()
        {
            double w = Math.Max(1, _settings.RegionW);
            double h = Math.Max(1, _settings.RegionH);
            return w / h;
        }

        private void CaptureTick()
        {
            ScreenCapturer.CaptureInto(ref _frame, ScreenCapturer.AbsoluteRegion(_settings));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.Black);
            if (_frame == null) return;

            g.InterpolationMode = _settings.Smooth
                ? InterpolationMode.HighQualityBicubic
                : InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            // Aspect-fit the frame into the client area. When windowed, the client
            // aspect already matches (flush). When fullscreen, this letterboxes the
            // square map centered.
            var dst = FitRect(_frame.Size, ClientRectangle);
            g.DrawImage(_frame, dst);
        }

        private static Rectangle FitRect(Size src, Rectangle bounds)
        {
            if (src.Width < 1 || src.Height < 1) return bounds;
            double srcAspect = (double)src.Width / src.Height;
            double dstAspect = (double)bounds.Width / Math.Max(1, bounds.Height);
            int w, h;
            if (srcAspect > dstAspect)
            {
                w = bounds.Width;
                h = (int)Math.Round(bounds.Width / srcAspect);
            }
            else
            {
                h = bounds.Height;
                w = (int)Math.Round(bounds.Height * srcAspect);
            }
            int x = bounds.Left + (bounds.Width - w) / 2;
            int y = bounds.Top + (bounds.Height - h) / 2;
            return new Rectangle(x, y, w, h);
        }

        public void ToggleFullscreen()
        {
            if (_fullscreen) ExitFullscreen();
            else EnterFullscreen();
        }

        private void EnterFullscreen()
        {
            if (_fullscreen) return;
            _restoreBounds = Bounds;
            _fullscreen = true;
            _settings.MirrorFullscreen = true;
            var target = ScreenCapturer.MonitorBounds(_settings.TargetMonitor);
            Bounds = target;
            Invalidate();
        }

        private void ExitFullscreen()
        {
            if (!_fullscreen) return;
            _fullscreen = false;
            _settings.MirrorFullscreen = false;
            Bounds = _restoreBounds.Width > 0 ? _restoreBounds
                   : new Rectangle(Location.X, Location.Y, 320, 280);
            Invalidate();
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_NCLBUTTONDBLCLK:
                    ToggleFullscreen();
                    m.Result = IntPtr.Zero;
                    return;

                case WM_NCHITTEST:
                    if (!_fullscreen)
                    {
                        m.Result = (IntPtr)HitTest(m.LParam);
                        return;
                    }
                    break;

                case WM_SIZING:
                    if (!_fullscreen)
                    {
                        ConstrainAspect(ref m);
                        return;
                    }
                    break;
            }
            base.WndProc(ref m);
        }

        private int HitTest(IntPtr lParam)
        {
            int x = unchecked((short)(long)lParam);
            int y = unchecked((short)((long)lParam >> 16));
            var p = PointToClient(new Point(x, y));
            bool left = p.X <= EDGE;
            bool right = p.X >= ClientSize.Width - EDGE;
            bool top = p.Y <= EDGE;
            bool bottom = p.Y >= ClientSize.Height - EDGE;

            if (top && left) return HTTOPLEFT;
            if (top && right) return HTTOPRIGHT;
            if (bottom && left) return HTBOTTOMLEFT;
            if (bottom && right) return HTBOTTOMRIGHT;
            if (left) return HTLEFT;
            if (right) return HTRIGHT;
            if (top) return HTTOP;
            if (bottom) return HTBOTTOM;
            return HTCAPTION; // interior: drag to move
        }

        // Keep the window rectangle locked to the crop aspect ratio while dragging.
        private void ConstrainAspect(ref Message m)
        {
            var r = Marshal.PtrToStructure<RECT>(m.LParam);
            int edge = m.WParam.ToInt32();
            double aspect = Aspect();

            int width = r.Right - r.Left;
            int height = r.Bottom - r.Top;

            bool drivenByWidth =
                edge == WMSZ_LEFT || edge == WMSZ_RIGHT ||
                edge == WMSZ_TOPLEFT || edge == WMSZ_TOPRIGHT ||
                edge == WMSZ_BOTTOMLEFT || edge == WMSZ_BOTTOMRIGHT;

            if (drivenByWidth)
            {
                height = (int)Math.Round(width / aspect);
                if (edge == WMSZ_TOPLEFT || edge == WMSZ_TOPRIGHT)
                    r.Top = r.Bottom - height;
                else
                    r.Bottom = r.Top + height;
            }
            else
            {
                width = (int)Math.Round(height * aspect);
                r.Right = r.Left + width;
            }

            Marshal.StructureToPtr(r, m.LParam, false);
            m.Result = (IntPtr)1;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _timer.Stop();
            if (!_fullscreen)
            {
                _settings.MirrorX = Bounds.X;
                _settings.MirrorY = Bounds.Y;
                _settings.MirrorW = Bounds.Width;
                _settings.MirrorH = Bounds.Height;
            }
            _settings.HasMirrorBounds = true;
            _settings.Save();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _frame?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
