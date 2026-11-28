using System;
using System.Windows;
using System.Windows.Controls;
using HavRate.Core.Store;

namespace HavRate.Win10.Desktop.Views
{
    public partial class LabView : UserControl
    {
        private bool _syncing;

        public LabView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private HavocStore Store { get { return App.Store; } }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (Store != null)
            {
                Store.StateChanged -= OnStoreStateChanged;
                Store.StateChanged += OnStoreStateChanged;
                SyncFromStore();
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (Store != null)
            {
                Store.StateChanged -= OnStoreStateChanged;
            }
        }

        private void OnStoreStateChanged(object sender, EventArgs e)
        {
            SyncFromStore();
        }

        private void SyncFromStore()
        {
            if (Store == null) return;
            _syncing = true;
            try
            {
                AutoDetectUnitToggle.IsChecked = Store.AutoDetectCoinUnit;
                ShowSpecialGoldToggle.IsChecked = Store.ShowSpecialGoldSkin;
                ShowGoldToggle.IsChecked = Store.ShowGoldSkin;
            }
            finally
            {
                _syncing = false;
            }
        }

        private void LabToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_syncing || Store == null) return;
            if (ReferenceEquals(sender, AutoDetectUnitToggle))
            {
                Store.SetAutoDetectCoinUnit(AutoDetectUnitToggle.IsChecked == true);
            }
            else if (ReferenceEquals(sender, ShowSpecialGoldToggle))
            {
                Store.SetShowSpecialGoldSkin(ShowSpecialGoldToggle.IsChecked == true);
            }
            else if (ReferenceEquals(sender, ShowGoldToggle))
            {
                Store.SetShowGoldSkin(ShowGoldToggle.IsChecked == true);
            }
        }
    }
}
