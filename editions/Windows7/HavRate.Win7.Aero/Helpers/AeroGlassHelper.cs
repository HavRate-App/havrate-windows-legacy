using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace HavRate.Win7.Aero.Helpers
{
    /// <summary>
    /// Extends authentic Windows Vista / 7 DWM Aero Glass into the top command strip
    /// when running on real Vista / Windows 7 with DWM composition active.
    /// Gracefully falls back to rendered Aero Glass sky-blue sheen on newer OSes.
    /// </summary>
    public static class AeroGlassHelper
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int cxLeftWidth;
            public int cxRightWidth;
            public int cyTopHeight;
            public int cyBottomHeight;
        }

        [DllImport("dwmapi.dll", PreserveSig = false)]
        private static extern void DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS pMarInset);

        [DllImport("dwmapi.dll", PreserveSig = false)]
        private static extern void DwmIsCompositionEnabled(out bool pfEnabled);

        public static bool IsVistaOrWin7()
        {
            Version v = Environment.OSVersion.Version;
            return v.Major == 6 && (v.Minor == 0 || v.Minor == 1);
        }

        public static bool TryExtendTopAeroGlass(Window window, double dipTopHeight)
        {
            if (window == null || !IsVistaOrWin7() || SystemParameters.HighContrast)
            {
                return false;
            }

            try
            {
                bool enabled;
                DwmIsCompositionEnabled(out enabled);
                if (!enabled) return false;

                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return false;

                HwndSource source = HwndSource.FromHwnd(hwnd);
                if (source == null || source.CompositionTarget == null) return false;

                double dpiScaleY = source.CompositionTarget.TransformToDevice.M22;
                int topPixels = (int)Math.Round(dipTopHeight * dpiScaleY);

                source.CompositionTarget.BackgroundColor = Colors.Transparent;
                window.Background = Brushes.Transparent;

                var margins = new MARGINS
                {
                    cxLeftWidth = 0,
                    cxRightWidth = 0,
                    cyTopHeight = topPixels,
                    cyBottomHeight = 0
                };
                DwmExtendFrameIntoClientArea(hwnd, ref margins);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
