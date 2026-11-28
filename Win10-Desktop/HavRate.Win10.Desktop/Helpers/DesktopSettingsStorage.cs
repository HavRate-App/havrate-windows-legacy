using System;
using System.IO;
using System.Runtime.InteropServices;
using HavRate.Core.Store;

namespace HavRate.Win10.Desktop.Helpers
{
    public static class DesktopSettingsStorage
    {
        public static ISettingsStorage CreateDefault()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string path = Path.Combine(localAppData, "HavRate", "win10-desktop-settings.json");
            return new JsonFileSettingsStorage(path);
        }

        public static string GetArchitectureLabel()
        {
            try
            {
                Architecture arch = RuntimeInformation.ProcessArchitecture;
                switch (arch)
                {
                    case Architecture.Arm64: return "Windows ARM64";
                    case Architecture.X64: return "Windows x64";
                    case Architecture.X86: return "Windows x86";
                    default: return arch.ToString();
                }
            }
            catch
            {
                return Environment.Is64BitProcess ? "Windows x64" : "Windows x86";
            }
        }
    }
}
