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
            string path = Path.Combine(localAppData, "HavRate", "win7-aero-settings.json");
            return new JsonFileSettingsStorage(path);
        }

        public static string GetArchitectureLabel()
        {
            return Environment.Is64BitProcess ? "Windows 64-bit" : "Windows 32-bit (x86)";
        }
    }
}
