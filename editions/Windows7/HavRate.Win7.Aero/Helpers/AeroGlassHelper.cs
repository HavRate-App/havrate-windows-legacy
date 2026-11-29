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

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr LoadImage(IntPtr hinst, IntPtr lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        private const uint IMAGE_ICON = 1;
        private const uint LR_DEFAULTCOLOR = 0x0000;
        private const uint WM_SETICON = 0x0080;
        private const int SM_CXICON = 11;
        private const int SM_CYICON = 12;
        private const int SM_CXSMICON = 49;
        private const int SM_CYSMICON = 50;

        /// <summary>
        /// Assigns exact native pixel-crisp small (16x16 DPI-scaled) and big (32x32/48x48 DPI-scaled)
        /// icons directly from the EXE's Win32 RT_GROUP_ICON (#32512) so Windows 7 Taskbar and Alt-Tab
        /// never upscale the 16x16 frame.
        /// </summary>
        public static void ApplyNativeWindowIcons(Window window)
        {
            if (window == null) return;
            try
            {
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;
                IntPtr hInst = GetModuleHandle(null);
                if (hInst == IntPtr.Zero) return;

                IntPtr resId = new IntPtr(32512);
                IntPtr hBig = LoadImage(hInst, resId, IMAGE_ICON, GetSystemMetrics(SM_CXICON), GetSystemMetrics(SM_CYICON), LR_DEFAULTCOLOR);
                if (hBig != IntPtr.Zero)
                {
                    SendMessage(hwnd, WM_SETICON, new IntPtr(1), hBig);
                }

                IntPtr hSmall = LoadImage(hInst, resId, IMAGE_ICON, GetSystemMetrics(SM_CXSMICON), GetSystemMetrics(SM_CYSMICON), LR_DEFAULTCOLOR);
                if (hSmall != IntPtr.Zero)
                {
                    SendMessage(hwnd, WM_SETICON, IntPtr.Zero, hSmall);
                }
            }
            catch
            {
            }
        }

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
