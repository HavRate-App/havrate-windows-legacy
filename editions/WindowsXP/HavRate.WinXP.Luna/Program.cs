using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using HavRate.Core.Store;
using HavRate.WinXP.Luna.Forms;

namespace HavRate.WinXP.Luna
{
    internal static class Program
    {
        public static HavocStore Store { get; private set; }

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string path = Path.Combine(Path.Combine(appData, "HavRate"), "winxp-luna-settings.json");
            Store = new HavocStore(new JsonFileSettingsStorage(path));

            Application.Run(new MainForm());
        }

        public static bool CopyToClipboard(string text)
        {
            string safe = text ?? string.Empty;
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    Clipboard.SetText(safe);
                    return true;
                }
                catch
                {
                    Thread.Sleep(25);
                }
            }
            return false;
        }
    }
}
