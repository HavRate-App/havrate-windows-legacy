using System;
using System.Threading;
using System.Windows;

namespace HavRate.Win10.Desktop.Helpers
{
    public static class ClipboardHelper
    {
        public static bool CopyText(string text)
        {
            string safe = text ?? string.Empty;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    Clipboard.SetDataObject(safe, true);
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
