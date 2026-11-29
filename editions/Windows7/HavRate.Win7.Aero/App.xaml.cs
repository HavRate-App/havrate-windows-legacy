using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using HavRate.Core.Enums;
using HavRate.Core.Store;
using HavRate.Win7.Aero.Helpers;

namespace HavRate.Win7.Aero
{
    public partial class App : Application
    {
        public static HavocStore Store { get; private set; }
        public static MainWindow MainShell { get; private set; }

        private bool _smokeTestMode;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (e != null && e.Args != null)
            {
                for (int i = 0; i < e.Args.Length; i++)
                {
                    if (string.Equals(e.Args[i], "--smoke-test", StringComparison.OrdinalIgnoreCase))
                    {
                        _smokeTestMode = true;
                        break;
                    }
                }
            }

            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

            try
            {
                Store = new HavocStore(SettingsStorageFactory.CreateDefault());
                MainShell = new MainWindow();
                MainWindow = MainShell;

                if (_smokeTestMode)
                {
                    MainShell.ShowInTaskbar = false;
                    MainShell.WindowState = WindowState.Minimized;
                    MainShell.Loaded += OnSmokeWindowLoaded;
                }

                MainShell.Show();
            }
            catch (Exception ex)
            {
                ReportFatalError(ex);
                Shutdown(1);
            }
        }

        private void OnSmokeWindowLoaded(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(delegate
            {
                try
                {
                    MainShell.NavigateTo(AppDestination.Pure);
                    MainShell.NavigateTo(AppDestination.Advanced);
                    MainShell.NavigateTo(AppDestination.History);
                    MainShell.NavigateTo(AppDestination.Lab);
                    MainShell.NavigateTo(AppDestination.Settings);
                    MainShell.NavigateTo(AppDestination.Pure);
                    Shutdown(0);
                }
                catch (Exception ex)
                {
                    ReportFatalError(ex);
                    Shutdown(1);
                }
            }));
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            ReportFatalError(e.Exception);
            Shutdown(1);
        }

        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            ReportFatalError(e.ExceptionObject as Exception);
        }

        private void ReportFatalError(Exception ex)
        {
            string details = ex != null ? ex.ToString() : "Unknown startup error";
            if (_smokeTestMode)
            {
                try
                {
                    string errPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "smoke-error.txt");
                    File.WriteAllText(errPath, details);
                }
                catch
                {
                }
                return;
            }

            try
            {
                MessageBox.Show(
                    "程序启动时发生异常：\n\n" + (ex != null ? ex.Message : details),
                    "哈夫币折算器",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch
            {
            }
        }
    }
}
