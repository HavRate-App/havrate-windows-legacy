using System;
using System.Windows;
using HavRate.Core.Store;
using HavRate.Win10.Desktop.Helpers;
using Microsoft.Win32;

namespace HavRate.Win10.Desktop
{
    public partial class App : Application
    {
        public static HavocStore Store { get; private set; }
        public static MainWindow MainShell { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            Store = new HavocStore(DesktopSettingsStorage.CreateDefault());
            ThemeHelper.ApplyTheme(Resources, Store.ThemeMode);

            SystemEvents.UserPreferenceChanged += OnSystemUserPreferenceChanged;
            Store.ThemeChanged += OnStoreThemeChanged;

            MainShell = new MainWindow();
            MainWindow = MainShell;
            MainShell.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SystemEvents.UserPreferenceChanged -= OnSystemUserPreferenceChanged;
            if (Store != null)
            {
                Store.ThemeChanged -= OnStoreThemeChanged;
            }
            base.OnExit(e);
        }

        private void OnStoreThemeChanged(object sender, EventArgs e)
        {
            ThemeHelper.ApplyTheme(Resources, Store.ThemeMode, MainShell);
            if (MainShell != null)
            {
                MainShell.RefreshBackdropForTheme();
            }
        }

        private void OnSystemUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General || e.Category == UserPreferenceCategory.Color)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (Store != null)
                    {
                        ThemeHelper.ApplyTheme(Resources, Store.ThemeMode, MainShell);
                        if (MainShell != null)
                        {
                            MainShell.RefreshBackdropForTheme();
                        }
                    }
                }));
            }
        }
    }
}
