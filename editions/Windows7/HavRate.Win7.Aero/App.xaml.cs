using System.Windows;
using HavRate.Core.Store;
using HavRate.Win7.Aero.Helpers;

namespace HavRate.Win7.Aero
{
    public partial class App : Application
    {
        public static HavocStore Store { get; private set; }
        public static MainWindow MainShell { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Store = new HavocStore(SettingsStorageFactory.CreateDefault());
            MainShell = new MainWindow();
            MainWindow = MainShell;
            MainShell.Show();
        }
    }
}
