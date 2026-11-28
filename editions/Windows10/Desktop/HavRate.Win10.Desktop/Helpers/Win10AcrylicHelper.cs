using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace HavRate.Win10.Desktop.Helpers
{
    /// <summary>
    /// Enables authentic Windows 10 Fluent 1.0 Acrylic blur-behind via SetWindowCompositionAttribute
    /// and handles Win10 dark title bar / smooth resize fallback.
    /// </summary>
    public static class Win10AcrylicHelper
    {
        private enum AccentState
        {
            ACCENT_DISABLED = 0,
            ACCENT_ENABLE_GRADIENT = 1,
            ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
            ACCENT_ENABLE_BLURBEHIND = 3,
            ACCENT_ENABLE_ACRYLICBLURBEHIND = 4,
            ACCENT_INVALID_STATE = 5
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public AccentState AccentState;
            public int AccentFlags;
            public uint GradientColor;
            public int AnimationId;
        }

        private enum WindowCompositionAttribute
        {
            WCA_ACCENT_POLICY = 19
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public WindowCompositionAttribute Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        /// <summary>
        /// Applies authentic Windows 10 Acrylic backdrop (build 1803+) or falls back to BlurBehind.
        /// Returns true if a composition blur state was successfully enabled.
        /// </summary>
        public static bool ApplyBackdrop(Window window, bool isDark, bool useSolidFallbackForDrag = false)
        {
            if (window == null) return false;
            var helper = new WindowInteropHelper(window);
            IntPtr hwnd = helper.Handle;
            if (hwnd == IntPtr.Zero) return false;

            ApplyDarkFrameFlag(hwnd, isDark);

            if (SystemParameters.HighContrast)
            {
                SetAccentPolicy(hwnd, AccentState.ACCENT_DISABLED, 0);
                return false;
            }

            // ABGR byte order: 0xAABBGGRR
            uint acrylicTint = isDark ? 0xCC1B1B1Bu : 0xD4F0F0F0u;
            uint solidDragTint = isDark ? 0xFF1F1F1Fu : 0xFFEAEAEAu;

            if (useSolidFallbackForDrag)
            {
                return SetAccentPolicy(hwnd, AccentState.ACCENT_ENABLE_GRADIENT, solidDragTint);
            }

            if (SetAccentPolicy(hwnd, AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND, acrylicTint))
            {
                return true;
            }

            return SetAccentPolicy(hwnd, AccentState.ACCENT_ENABLE_BLURBEHIND, acrylicTint);
        }

        private static bool SetAccentPolicy(IntPtr hwnd, AccentState state, uint abgrColor)
        {
            IntPtr accentPtr = IntPtr.Zero;
            try
            {
                var accent = new AccentPolicy
                {
                    AccentState = state,
                    AccentFlags = 2,
                    GradientColor = abgrColor,
                    AnimationId = 0
                };

                int size = Marshal.SizeOf(accent);
                accentPtr = Marshal.AllocHGlobal(size);
                Marshal.StructureToPtr(accent, accentPtr, false);

                var data = new WindowCompositionAttributeData
                {
                    Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY,
                    SizeOfData = size,
                    Data = accentPtr
                };

                int result = SetWindowCompositionAttribute(hwnd, ref data);
                return result != 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (accentPtr != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(accentPtr);
                }
            }
        }

        private static void ApplyDarkFrameFlag(IntPtr hwnd, bool isDark)
        {
            try
            {
                int value = isDark ? 1 : 0;
                int hr = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int));
                if (hr != 0)
                {
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref value, sizeof(int));
                }
            }
            catch
            {
                // Ignore on builds without immersive dark mode attribute.
            }
        }
    }
}
