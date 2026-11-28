using System.IO;
using System.Runtime.InteropServices;
using HavRate.Core.Store;
using Windows.Storage;

namespace HavRate.Win10.UWP.Helpers
{
    public static class UwpSettingsStorage
    {
        public static string ArchitectureLabel
        {
            get
            {
                switch (RuntimeInformation.ProcessArchitecture)
                {
                    case Architecture.Arm64: return "ARM64";
                    case Architecture.X64: return "x64";
                    case Architecture.X86: return "x86";
                    default: return RuntimeInformation.ProcessArchitecture.ToString();
                }
            }
        }

        public static ISettingsStorage CreateDefault()
        {
            string path = Path.Combine(ApplicationData.Current.LocalFolder.Path, "settings.json");
            return new JsonFileSettingsStorage(path);
        }
    }
}
