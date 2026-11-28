using System;
using System.IO;
using HavRate.Core.Store;

namespace HavRate.Win7.Aero.Helpers
{
    public static class SettingsStorageFactory
    {
        public static ISettingsStorage CreateDefault()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dir = Path.Combine(localAppData, "HavRate");
            string path = Path.Combine(dir, "win7-aero-settings.json");
            return new JsonFileSettingsStorage(path);
        }

        public static string GetArchitectureLabel()
        {
            return IntPtr.Size == 8 ? "Windows 64-bit" : "Windows 32-bit (x86)";
        }
    }
}
