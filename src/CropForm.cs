using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LolMinimapMirror
{
    // Fullscreen overlay over the source monitor showing a screenshot. The user
    // drags a rectangle over the minimap; the result is returned in physical
    // pixels relative to that monitor. DPI-robust: all mapping is done in the
    // captured bitmap's pixel space.
    public class CropForm : Form
    {
        private readonly Bitmap _shot;        // physical-resolution screenshot
        private readonly Rectangle _monBounds; // source monitor bounds
        private Rectangle _selDisplay;         // selection in client/display coords
        private bool _dragging;
        private bool _moving;
        private Point _dragStart;
        private Rectangle _selAtDragStart;

        public Rectangle ResultRegion { get; private set; } // relative to monitor, physical px

        public CropForm(int sourceMonitor, AppSettings settings)
        {
            _monBounds = ScreenCapturer.MonitorBounds(sourceMonitor);
            _shot = ScreenCapturer.CaptureMonitor(sourceMonitor);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = _monBounds;
            BackColor = Color.Black;
            DoubleBuffered = true;
            KeyPreview = true;
            TopMost = true;
            Cursor = Cursors.Cross;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            // Seed the selection from the current saved region.
            _selDisplay = BitmapToDisplay(new Rectangle(settings.RegionX, settings.RegionY, settings.RegionW, settings.RegionH));

            MouseDown += OnMouseDown;
            MouseMove += OnMouseMove;
            MouseUp += OnMouseUp;
            MouseDoubleClick += (s, e) => Confirm();
            KeyDown += OnKeyDown;
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            else if (e.KeyCode == Keys.Enter) Confirm();
        }

        private double ScaleX => (double)ClientSize.Width / _shot.Width;
        private double ScaleY => (double)ClientSize.Height / _shot.Height;

        private Rectangle BitmapToDisplay(Rectangle b) => new Rectangle(
            (int)Math.Round(b.X * ScaleX), (int)Math.Round(b.Y * ScaleY),
            (int)Math.Round(b.Width * ScaleX), (int)Math.Round(b.Height * ScaleY));

        private Rectangle DisplayToBitmap(Rectangle d) => new Rectangle(
            (int)Math.Round(d.X / ScaleX), (int)Math.Round(d.Y / ScaleY),
            (int)Math.Round(d.Width / ScaleX), (int)Math.Round(d.Height / ScaleY));

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _dragStart = e.Location;
            if (_selDisplay.Contains(e.Location))
            {
                _moving = true;
                _selAtDragStart = _selDisplay;
            }
            else
            {
                _dragging = true;
                _selDisplay = new Rectangle(e.X, e.Y, 0, 0);
            }
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                int x = Math.Min(_dragStart.X, e.X);
                int y = Math.Min(_dragStart.Y, e.Y);
                int w = Math.Abs(e.X - _dragStart.X);
                int h = Math.Abs(e.Y - _dragStart.Y);
                _selDisplay = new Rectangle(x, y, w, h);
                Invalidate();
            }
            else if (_moving)
            {
                int dx = e.X - _dragStart.X;
                int dy = e.Y - _dragStart.Y;
                var r = _selAtDragStart;
                r.Offset(dx, dy);
                r.X = Math.Max(0, Math.Min(r.X, ClientSize.Width - r.Width));
                r.Y = Math.Max(0, Math.Min(r.Y, ClientSize.Height - r.Height));
                _selDisplay = r;
                Invalidate();
            }
        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
            _moving = false;
        }

        private void Confirm()
        {
            if (_selDisplay.Width < 4 || _selDisplay.Height < 4)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }
            var bmp = DisplayToBitmap(_selDisplay);
            bmp.X = Math.Max(0, bmp.X);
            bmp.Y = Math.Max(0, bmp.Y);
            bmp.Width = Math.Min(bmp.Width, _shot.Width - bmp.X);
            bmp.Height = Math.Min(bmp.Height, _shot.Height - bmp.Y);
            ResultRegion = bmp;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.DrawImage(_shot, ClientRectangle);

            // Dim everything outside the selection.
            using (var dim = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
            {
                var sel = _selDisplay;
                g.FillRectangle(dim, new Rectangle(0, 0, ClientSize.Width, sel.Top));
                g.FillRectangle(dim, new Rectangle(0, sel.Bottom, ClientSize.Width, ClientSize.Height - sel.Bottom));
                g.FillRectangle(dim, new Rectangle(0, sel.Top, sel.Left, sel.Height));
                g.FillRectangle(dim, new Rectangle(sel.Right, sel.Top, ClientSize.Width - sel.Right, sel.Height));
            }

            using (var pen = new Pen(Color.FromArgb(255, 200, 170, 110), 2))
            {
                g.DrawRectangle(pen, _selDisplay);
            }

            var px = DisplayToBitmap(_selDisplay);
            string info = $"Minimap region: {px.Width} x {px.Height} px  (at {px.X}, {px.Y})\n" +
                          "Drag to select  |  drag inside box to move  |  Enter / double-click = confirm  |  Esc = cancel";
            DrawHud(g, info);
        }

        private void DrawHud(Graphics g, string text)
        {
            using (var font = new Font("Segoe UI", 11f, FontStyle.Regular))
            {
                var size = g.MeasureString(text, font);
                var box = new RectangleF(20, 20, size.Width + 24, size.Height + 18);
                using (var bg = new SolidBrush(Color.FromArgb(190, 10, 14, 20)))
                using (var fg = new SolidBrush(Color.FromArgb(230, 235, 245)))
                {
                    g.FillRectangle(bg, box);
                    g.DrawString(text, font, fg, box.X + 12, box.Y + 9);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _shot?.Dispose();
            base.Dispose(disposing);
        }
    }
}
