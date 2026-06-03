using System;
using System.Drawing;
using System.Windows.Forms;

namespace LolMinimapMirror
{
    // Read-only screen capture using GDI (Graphics.CopyFromScreen wraps the same
    // BitBlt that screenshot/streaming tools use). It only reads screen pixels;
    // it never touches the game process, so it stays within Riot ToS / Vanguard.
    public static class ScreenCapturer
    {
        public static Rectangle MonitorBounds(int index)
        {
            var screens = Screen.AllScreens;
            if (index < 0 || index >= screens.Length) index = 0;
            return screens[index].Bounds;
        }

        public static int MonitorCount => Screen.AllScreens.Length;

        // Absolute (virtual-desktop) capture rectangle for the configured region.
        public static Rectangle AbsoluteRegion(AppSettings s)
        {
            var mon = MonitorBounds(s.SourceMonitor);
            int x = mon.Left + s.RegionX;
            int y = mon.Top + s.RegionY;
            int w = Math.Max(1, s.RegionW);
            int h = Math.Max(1, s.RegionH);

            // Clamp inside the monitor so we never read off-screen.
            if (x < mon.Left) x = mon.Left;
            if (y < mon.Top) y = mon.Top;
            if (x + w > mon.Right) w = Math.Max(1, mon.Right - x);
            if (y + h > mon.Bottom) h = Math.Max(1, mon.Bottom - y);
            return new Rectangle(x, y, w, h);
        }

        // Capture an arbitrary absolute rectangle into a reusable bitmap.
        public static void CaptureInto(ref Bitmap buffer, Rectangle abs)
        {
            if (abs.Width < 1 || abs.Height < 1) return;
            if (buffer == null || buffer.Width != abs.Width || buffer.Height != abs.Height)
            {
                buffer?.Dispose();
                buffer = new Bitmap(abs.Width, abs.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            }
            using (var g = Graphics.FromImage(buffer))
            {
                try
                {
                    g.CopyFromScreen(abs.Left, abs.Top, 0, 0, abs.Size, CopyPixelOperation.SourceCopy);
                }
                catch
                {
                    // Transient failures (e.g. secure desktop) are ignored.
                }
            }
        }

        // Full screenshot of a monitor, used by the visual crop tool.
        public static Bitmap CaptureMonitor(int index)
        {
            var b = MonitorBounds(index);
            var bmp = new Bitmap(b.Width, b.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(b.Left, b.Top, 0, 0, b.Size, CopyPixelOperation.SourceCopy);
            }
            return bmp;
        }
    }
}
