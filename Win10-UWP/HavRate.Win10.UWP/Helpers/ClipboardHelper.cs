using Windows.ApplicationModel.DataTransfer;

namespace HavRate.Win10.UWP.Helpers
{
    public static class ClipboardHelper
    {
        public static void CopyText(string text)
        {
            var package = new DataPackage
            {
                RequestedOperation = DataPackageOperation.Copy
            };
            package.SetText(text ?? string.Empty);
            Clipboard.SetContent(package);
            try
            {
                Clipboard.Flush();
            }
            catch
            {
                // Ignore transient clipboard flush lock.
            }
        }
    }
}
