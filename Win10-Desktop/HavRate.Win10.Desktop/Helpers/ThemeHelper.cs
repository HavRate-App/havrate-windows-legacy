using System;
using System.Windows;
using System.Windows.Media;
using HavRate.Core.Enums;
using Microsoft.Win32;

namespace HavRate.Win10.Desktop.Helpers
{
    public static class ThemeHelper
    {
        public static bool IsCurrentlyDark { get; private set; }

        public static bool IsSystemDarkMode()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int)
                        {
                            return (int)val == 0;
                        }
                    }
                }
            }
            catch
            {
                // Fallback to Light when registry unavailable.
            }
            return false;
        }

        public static Color GetWindowsAccentColor()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\DWM"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AccentColor");
                        if (val is int)
                        {
                            uint abgr = unchecked((uint)(int)val);
                            byte r = (byte)(abgr & 0xFF);
                            byte g = (byte)((abgr >> 8) & 0xFF);
                            byte b = (byte)((abgr >> 16) & 0xFF);
                            if (r != 0 || g != 0 || b != 0)
                            {
                                return Color.FromRgb(r, g, b);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore and try SystemParameters.
            }

            try
            {
                Color glass = SystemParameters.WindowGlassColor;
                if (glass.R != 0 || glass.G != 0 || glass.B != 0)
                {
                    return Color.FromRgb(glass.R, glass.G, glass.B);
                }
            }
            catch
            {
                // Fallback to iconic Windows 10 Blue.
            }

            return Color.FromRgb(0x00, 0x78, 0xD7);
        }

        public static bool ResolveIsDark(ThemeMode mode)
        {
            switch (mode)
            {
                case ThemeMode.Dark: return true;
                case ThemeMode.Light: return false;
                default: return IsSystemDarkMode();
            }
        }

        public static void ApplyTheme(ResourceDictionary resources, ThemeMode mode, Window window = null)
        {
            if (resources == null) return;

            bool isDark = ResolveIsDark(mode);
            IsCurrentlyDark = isDark;

            Color accent = GetWindowsAccentColor();
            Color accentHover = Blend(accent, isDark ? Colors.White : Colors.Black, 0.14);
            Color accentPressed = Blend(accent, isDark ? Colors.White : Colors.Black, 0.28);
            Color accentSoft = Color.FromArgb(isDark ? (byte)0x38 : (byte)0x20, accent.R, accent.G, accent.B);
            Color accentText = isDark ? Blend(accent, Colors.White, 0.35) : accent;

            SetBrush(resources, "Win10AccentBrush", accent);
            SetBrush(resources, "Win10AccentHoverBrush", accentHover);
            SetBrush(resources, "Win10AccentPressedBrush", accentPressed);
            SetBrush(resources, "Win10AccentSoftBrush", accentSoft);
            SetBrush(resources, "Win10AccentTextBrush", accentText);

            if (isDark)
            {
                SetBrush(resources, "Win10PageBgBrush", Color.FromRgb(0x1F, 0x1F, 0x1F));
                SetBrush(resources, "Win10SidebarOverlayBrush", Color.FromArgb(0x88, 0x17, 0x17, 0x17));
                SetBrush(resources, "Win10SidebarSolidBrush", Color.FromRgb(0x17, 0x17, 0x17));
                SetBrush(resources, "Win10TitleBarOverlayBrush", Color.FromArgb(0x90, 0x14, 0x14, 0x14));
                SetBrush(resources, "Win10CardBgBrush", Color.FromRgb(0x2B, 0x2B, 0x2B));
                SetBrush(resources, "Win10CardBorderBrush", Color.FromRgb(0x40, 0x40, 0x40));
                SetBrush(resources, "Win10SubtleFillBrush", Color.FromRgb(0x33, 0x33, 0x33));
                SetBrush(resources, "Win10RevealHoverFillBrush", Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF));
                SetBrush(resources, "Win10RevealPressedFillBrush", Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF));
                SetBrush(resources, "Win10RevealBorderBrush", Color.FromArgb(0x66, 0xFF, 0xFF, 0xFF));
                SetBrush(resources, "Win10ControlBgBrush", Color.FromRgb(0x33, 0x33, 0x33));
                SetBrush(resources, "Win10ControlBorderBrush", Color.FromRgb(0x66, 0x66, 0x66));
                SetBrush(resources, "Win10InputBgBrush", Color.FromRgb(0x1B, 0x1B, 0x1B));
                SetBrush(resources, "Win10TextPrimaryBrush", Color.FromRgb(0xFF, 0xFF, 0xFF));
                SetBrush(resources, "Win10TextSecondaryBrush", Color.FromRgb(0xB8, 0xB8, 0xB8));
                SetBrush(resources, "Win10TextMutedBrush", Color.FromRgb(0x8A, 0x8A, 0x8A));
                SetBrush(resources, "Win10DangerBrush", Color.FromRgb(0xFF, 0x6B, 0x70));
                SetBrush(resources, "Win10SuccessBrush", Color.FromRgb(0x52, 0xC4, 0x1A));
                SetBrush(resources, "Win10ToastBgBrush", Color.FromRgb(0x2E, 0x2E, 0x2E));
                SetBrush(resources, "Win10ToastBorderBrush", Color.FromRgb(0x55, 0x55, 0x55));
                SetBrush(resources, "Win10WindowBorderBrush", Color.FromRgb(0x45, 0x45, 0x45));
                SetBrush(resources, "Win10ChipBgBrush", Color.FromRgb(0x35, 0x35, 0x35));
            }
            else
            {
                SetBrush(resources, "Win10PageBgBrush", Color.FromRgb(0xFF, 0xFF, 0xFF));
                SetBrush(resources, "Win10SidebarOverlayBrush", Color.FromArgb(0x70, 0xEC, 0xEC, 0xEC));
                SetBrush(resources, "Win10SidebarSolidBrush", Color.FromRgb(0xEC, 0xEC, 0xEC));
                SetBrush(resources, "Win10TitleBarOverlayBrush", Color.FromArgb(0x78, 0xE6, 0xE6, 0xE6));
                SetBrush(resources, "Win10CardBgBrush", Color.FromRgb(0xF6, 0xF6, 0xF6));
                SetBrush(resources, "Win10CardBorderBrush", Color.FromRgb(0xDC, 0xDC, 0xDC));
                SetBrush(resources, "Win10SubtleFillBrush", Color.FromRgb(0xEC, 0xEC, 0xEC));
                SetBrush(resources, "Win10RevealHoverFillBrush", Color.FromArgb(0x16, 0x00, 0x00, 0x00));
                SetBrush(resources, "Win10RevealPressedFillBrush", Color.FromArgb(0x26, 0x00, 0x00, 0x00));
                SetBrush(resources, "Win10RevealBorderBrush", Color.FromArgb(0x55, 0x00, 0x00, 0x00));
                SetBrush(resources, "Win10ControlBgBrush", Color.FromRgb(0xE6, 0xE6, 0xE6));
                SetBrush(resources, "Win10ControlBorderBrush", Color.FromRgb(0x99, 0x99, 0x99));
                SetBrush(resources, "Win10InputBgBrush", Color.FromRgb(0xFF, 0xFF, 0xFF));
                SetBrush(resources, "Win10TextPrimaryBrush", Color.FromRgb(0x11, 0x11, 0x11));
                SetBrush(resources, "Win10TextSecondaryBrush", Color.FromRgb(0x5A, 0x5A, 0x5A));
                SetBrush(resources, "Win10TextMutedBrush", Color.FromRgb(0x76, 0x76, 0x76));
                SetBrush(resources, "Win10DangerBrush", Color.FromRgb(0xD1, 0x34, 0x38));
                SetBrush(resources, "Win10SuccessBrush", Color.FromRgb(0x10, 0x7C, 0x10));
                SetBrush(resources, "Win10ToastBgBrush", Color.FromRgb(0xF2, 0xF2, 0xF2));
                SetBrush(resources, "Win10ToastBorderBrush", Color.FromRgb(0xC8, 0xC8, 0xC8));
                SetBrush(resources, "Win10WindowBorderBrush", Color.FromRgb(0xB8, 0xB8, 0xB8));
                SetBrush(resources, "Win10ChipBgBrush", Color.FromRgb(0xE4, 0xE4, 0xE4));
            }

            if (window != null)
            {
                Win10AcrylicHelper.ApplyBackdrop(window, isDark);
            }
        }

        private static void SetBrush(ResourceDictionary resources, string key, Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            resources[key] = brush;
        }

        private static Color Blend(Color a, Color b, double factor)
        {
            byte r = (byte)Math.Max(0, Math.Min(255, Math.Round(a.R + (b.R - a.R) * factor)));
            byte g = (byte)Math.Max(0, Math.Min(255, Math.Round(a.G + (b.G - a.G) * factor)));
            byte bl = (byte)Math.Max(0, Math.Min(255, Math.Round(a.B + (b.B - a.B) * factor)));
            return Color.FromRgb(r, g, bl);
        }
    }
}
