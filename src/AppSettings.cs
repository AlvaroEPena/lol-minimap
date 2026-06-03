using System;
using System.IO;
using System.Text.Json;

namespace LolMinimapMirror
{
    // Plain, serializable settings. All values are user-changeable and saved to
    // %APPDATA%\LolMinimapMirror\settings.json so they persist between runs.
    public class AppSettings
    {
        // Which monitor League runs on / which monitor to mirror onto.
        public int SourceMonitor { get; set; } = 0;
        public int TargetMonitor { get; set; } = 1;

        // Minimap capture box, in physical pixels RELATIVE to the source monitor's
        // top-left corner. Set via the visual crop tool.
        public int RegionX { get; set; } = 1607;
        public int RegionY { get; set; } = 807;
        public int RegionW { get; set; } = 313;
        public int RegionH { get; set; } = 273;

        public int Fps { get; set; } = 30;
        public bool AlwaysOnTop { get; set; } = true;
        public bool Smooth { get; set; } = false;

        // Tray behavior.
        public bool MinimizeToTray { get; set; } = true;
        public bool CloseToTray { get; set; } = false;

        // Remembered mirror window placement.
        public bool HasMirrorBounds { get; set; } = false;
        public int MirrorX { get; set; }
        public int MirrorY { get; set; }
        public int MirrorW { get; set; } = 320;
        public int MirrorH { get; set; } = 280;
        public bool MirrorFullscreen { get; set; } = false;

        // Public so the settings window can open this folder in Explorer.
        public static string DirectoryPath
        {
            get
            {
                var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LolMinimapMirror");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        public static string FilePath => Path.Combine(DirectoryPath, "settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    var s = JsonSerializer.Deserialize<AppSettings>(json);
                    if (s != null) return s;
                }
            }
            catch
            {
                // Corrupt/missing file -> fall back to defaults.
            }
            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(DirectoryPath);
                string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(FilePath, json);
            }
            catch
            {
                // Best-effort; ignore disk errors.
            }
        }
    }
}
