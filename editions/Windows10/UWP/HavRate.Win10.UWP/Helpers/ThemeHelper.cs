using System.Collections.Generic;
using HavRate.Core.Enums;
using Windows.UI;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media;

namespace HavRate.Win10.UWP.Helpers
{
    public static class ThemeHelper
    {
        public static ElementTheme ToElementTheme(ThemeMode mode)
        {
            switch (mode)
            {
                case ThemeMode.Light: return ElementTheme.Light;
                case ThemeMode.Dark: return ElementTheme.Dark;
                default: return ElementTheme.Default;
            }
        }

        public static void ApplyTheme(FrameworkElement root, ThemeMode mode)
        {
            root.RequestedTheme = ToElementTheme(mode);
            UpdateTitleBarColors(root.ActualTheme);
        }

        public static void UpdateTitleBarColors(ElementTheme actualTheme)
        {
            ApplicationViewTitleBar titleBar = ApplicationView.GetForCurrentView().TitleBar;
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;

            bool isDark = actualTheme == ElementTheme.Dark;
            if (isDark)
            {
                titleBar.ButtonForegroundColor = Colors.White;
                titleBar.ButtonHoverForegroundColor = Colors.White;
                titleBar.ButtonHoverBackgroundColor = Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF);
                titleBar.ButtonPressedForegroundColor = Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF);
                titleBar.ButtonPressedBackgroundColor = Color.FromArgb(0x36, 0xFF, 0xFF, 0xFF);
                titleBar.ButtonInactiveForegroundColor = Color.FromArgb(0x88, 0xFF, 0xFF, 0xFF);
            }
            else
            {
                titleBar.ButtonForegroundColor = Colors.Black;
                titleBar.ButtonHoverForegroundColor = Colors.Black;
                titleBar.ButtonHoverBackgroundColor = Color.FromArgb(0x18, 0x00, 0x00, 0x00);
                titleBar.ButtonPressedForegroundColor = Color.FromArgb(0xCC, 0x00, 0x00, 0x00);
                titleBar.ButtonPressedBackgroundColor = Color.FromArgb(0x28, 0x00, 0x00, 0x00);
                titleBar.ButtonInactiveForegroundColor = Color.FromArgb(0x88, 0x00, 0x00, 0x00);
            }
        }

        public static Brush GetThemeBrush(FrameworkElement scope, string key)
        {
            ElementTheme actual = scope.ActualTheme;
            string[] themeKeys = actual == ElementTheme.Light
                ? new[] { "Light", "Default" }
                : new[] { "Dark", "Default" };

            Brush found;
            if (TryFindInDictionary(Application.Current.Resources, themeKeys, key, out found) && found != null)
            {
                return found;
            }

            object fallback;
            if (Application.Current.Resources.TryGetValue(key, out fallback) && fallback is Brush)
            {
                return (Brush)fallback;
            }

            return new SolidColorBrush(actual == ElementTheme.Dark ? Colors.White : Colors.Black);
        }

        private static bool TryFindInDictionary(
            ResourceDictionary dict,
            string[] themeKeys,
            string resourceKey,
            out Brush brush)
        {
            for (int t = 0; t < themeKeys.Length; t++)
            {
                object tdObj;
                if (dict.ThemeDictionaries.TryGetValue(themeKeys[t], out tdObj) && tdObj is ResourceDictionary)
                {
                    var td = (ResourceDictionary)tdObj;
                    object val;
                    if (td.TryGetValue(resourceKey, out val) && val is Brush)
                    {
                        brush = (Brush)val;
                        return true;
                    }
                }
            }

            IList<ResourceDictionary> merged = dict.MergedDictionaries;
            for (int i = merged.Count - 1; i >= 0; i--)
            {
                if (TryFindInDictionary(merged[i], themeKeys, resourceKey, out brush))
                {
                    return true;
                }
            }

            brush = null;
            return false;
        }
    }
}
