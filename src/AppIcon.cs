using System;
using System.Drawing;
using System.Linq;
using System.Reflection;

namespace LolMinimapMirror
{
    // Loads the app icon from an embedded PNG (assets/icon.png) if present.
    // Falls back to null so the build/run works even before the image is added.
    public static class AppIcon
    {
        private static Icon _cached;
        private static bool _tried;

        public static Icon Get()
        {
            if (_tried) return _cached;
            _tried = true;
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                var name = asm.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith("icon.png", StringComparison.OrdinalIgnoreCase));
                if (name != null)
                {
                    using (var s = asm.GetManifestResourceStream(name))
                    using (var bmp = new Bitmap(s))
                    {
                        _cached = Icon.FromHandle(bmp.GetHicon());
                    }
                }
            }
            catch
            {
                _cached = null;
            }
            return _cached;
        }
    }
}
