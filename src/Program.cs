using System;
using System.Windows.Forms;

namespace LolMinimapMirror
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var settings = AppSettings.Load();
            Application.Run(new SettingsForm(settings));
        }
    }
}
