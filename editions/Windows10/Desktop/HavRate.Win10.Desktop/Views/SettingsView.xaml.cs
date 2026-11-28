using System;
using System.Windows;
using System.Windows.Controls;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.Win10.Desktop.Helpers;

namespace HavRate.Win10.Desktop.Views
{
    public partial class SettingsView : UserControl
    {
        private bool _syncing;

        public SettingsView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private HavocStore Store { get { return App.Store; } }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            RuntimeArchText.Text = DesktopSettingsStorage.GetArchitectureLabel();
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
                StartPageCombo.SelectedIndex = Store.StartPage == StartPageOption.Advanced ? 1 : 0;

                SyncTextBox(DefaultRateBox, Store.DefaultRateText);
                ClearDefaultRateButton.Visibility = string.IsNullOrEmpty(Store.DefaultRateText) ? Visibility.Collapsed : Visibility.Visible;
                DefaultRateErrorText.Visibility = Store.IsDefaultRateInvalid ? Visibility.Visible : Visibility.Collapsed;

                DefaultUnitCombo.SelectedIndex = Array.IndexOf(EnumExtensions.AllCoinUnits, Store.DefaultCoinUnit);

                SyncTextBox(DefaultABigPriceBox, Store.DefaultABigAmmoPriceText);
                SyncTextBox(DefaultTier6PriceBox, Store.DefaultTier6ArmorPriceText);
                SyncTextBox(DefaultRedAmmoPriceBox, Store.DefaultRedAmmoPriceText);

                PrecisionCombo.SelectedIndex = Array.IndexOf(EnumExtensions.AllAmountPrecisions, Store.AmountPrecision);
                RoundingCombo.SelectedIndex = Array.IndexOf(EnumExtensions.AllAmountRoundings, Store.AmountRounding);
                SeparatorCombo.SelectedIndex = Array.IndexOf(EnumExtensions.AllRemarkSeparators, Store.RemarkSeparator);

                CalcState sample = Store.SettingsSampleCalcState;
                if (sample.IsValid)
                {
                    SampleCalcText.Text = "示例（53.05M 按 1:53）：¥" + sample.RmbFormatted;
                    SampleRemarkText.Text = "预览：" + sample.Remark;
                }

                IncludePriceToggle.IsChecked = Store.IncludeSpecialItemPriceInRemark;
                ThemeCombo.SelectedIndex = Array.IndexOf(EnumExtensions.AllThemeModes, Store.ThemeMode);

                LayerSkinsToggle.IsChecked = Store.DefaultShowSkinsLayer;
                LayerSafeBoxToggle.IsChecked = Store.DefaultShowSafeBoxLayer;
                LayerBaseToggle.IsChecked = Store.DefaultShowBaseLayer;
                LayerSpecialToggle.IsChecked = Store.DefaultShowSpecialItemsLayer;

                AutoSaveHistoryToggle.IsChecked = Store.AutoSaveHistory;
                HistoryLimitCombo.SelectedIndex = Array.IndexOf(HavocStore.HistoryLimitOptions, Store.HistoryLimit);
                ClearHistoryButton.IsEnabled = Store.HistoryEntries.Count > 0;
            }
            finally
            {
                _syncing = false;
            }
        }

        private static void SyncTextBox(TextBox box, string value)
        {
            string safe = value ?? string.Empty;
            if (box.Text != safe)
            {
                box.Text = safe;
                box.CaretIndex = safe.Length;
            }
        }

        private void StartPageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncing || Store == null) return;
            Store.SetStartPage(StartPageCombo.SelectedIndex == 1 ? StartPageOption.Advanced : StartPageOption.Pure);
        }

        private void DefaultRateBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncing || Store == null) return;
            Store.SetDefaultRate(DefaultRateBox.Text);
        }

        private void ClearDefaultRateButton_Click(object sender, RoutedEventArgs e)
        {
            if (Store != null) Store.SetDefaultRate(string.Empty);
        }

        private void DefaultUnitCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncing || Store == null) return;
            int idx = DefaultUnitCombo.SelectedIndex;
            if (idx >= 0 && idx < EnumExtensions.AllCoinUnits.Length)
            {
                Store.SetDefaultCoinUnit(EnumExtensions.AllCoinUnits[idx]);
            }
        }

        private void DefaultPriceBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncing || Store == null) return;
            if (ReferenceEquals(sender, DefaultABigPriceBox)) Store.SetDefaultABigAmmoPrice(DefaultABigPriceBox.Text);
            else if (ReferenceEquals(sender, DefaultTier6PriceBox)) Store.SetDefaultTier6ArmorPrice(DefaultTier6PriceBox.Text);
            else if (ReferenceEquals(sender, DefaultRedAmmoPriceBox)) Store.SetDefaultRedAmmoPrice(DefaultRedAmmoPriceBox.Text);
        }

        private void PrecisionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncing || Store == null) return;
            int idx = PrecisionCombo.SelectedIndex;
            if (idx >= 0 && idx < EnumExtensions.AllAmountPrecisions.Length)
            {
                Store.SetAmountPrecision(EnumExtensions.AllAmountPrecisions[idx]);
            }
        }

        private void RoundingCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncing || Store == null) return;
            int idx = RoundingCombo.SelectedIndex;
            if (idx >= 0 && idx < EnumExtensions.AllAmountRoundings.Length)
            {
                Store.SetAmountRounding(EnumExtensions.AllAmountRoundings[idx]);
            }
        }

        private void SeparatorCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncing || Store == null) return;
            int idx = SeparatorCombo.SelectedIndex;
            if (idx >= 0 && idx < EnumExtensions.AllRemarkSeparators.Length)
            {
                Store.SetRemarkSeparator(EnumExtensions.AllRemarkSeparators[idx]);
            }
        }

        private void IncludePriceToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_syncing || Store == null) return;
            Store.SetIncludeSpecialItemPriceInRemark(IncludePriceToggle.IsChecked == true);
        }

        private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncing || Store == null) return;
            int idx = ThemeCombo.SelectedIndex;
            if (idx >= 0 && idx < EnumExtensions.AllThemeModes.Length)
            {
                Store.SetThemeMode(EnumExtensions.AllThemeModes[idx]);
            }
        }

        private void DefaultLayerToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_syncing || Store == null) return;
            if (ReferenceEquals(sender, LayerSkinsToggle)) Store.SetDefaultShowSkinsLayer(LayerSkinsToggle.IsChecked == true);
            else if (ReferenceEquals(sender, LayerSafeBoxToggle)) Store.SetDefaultShowSafeBoxLayer(LayerSafeBoxToggle.IsChecked == true);
            else if (ReferenceEquals(sender, LayerBaseToggle)) Store.SetDefaultShowBaseLayer(LayerBaseToggle.IsChecked == true);
            else if (ReferenceEquals(sender, LayerSpecialToggle)) Store.SetDefaultShowSpecialItemsLayer(LayerSpecialToggle.IsChecked == true);
        }

        private void AutoSaveHistoryToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_syncing || Store == null) return;
            Store.SetAutoSaveHistory(AutoSaveHistoryToggle.IsChecked == true);
        }

        private void HistoryLimitCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncing || Store == null) return;
            int idx = HistoryLimitCombo.SelectedIndex;
            if (idx >= 0 && idx < HavocStore.HistoryLimitOptions.Length)
            {
                Store.SetHistoryLimit(HavocStore.HistoryLimitOptions[idx]);
            }
        }

        private void ClearHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            if (Store == null || Store.HistoryEntries.Count == 0) return;
            MessageBoxResult res = MessageBox.Show(
                Window.GetWindow(this),
                "确定要清空全部折算历史记录吗？此操作无法撤销。",
                "清空历史记录",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                Store.ClearHistory();
                if (App.MainShell != null) App.MainShell.ShowToast("已清空全部历史记录");
            }
        }

        private void ResetDefaultsButton_Click(object sender, RoutedEventArgs e)
        {
            if (Store == null) return;
            MessageBoxResult res = MessageBox.Show(
                Window.GetWindow(this),
                "将「设置」中的所有偏好恢复为默认值（不影响历史记录和实验室开关）？",
                "恢复默认设置",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                Store.ResetDefaultSettings();
                if (App.MainShell != null) App.MainShell.ShowToast("已恢复默认设置");
            }
        }
    }
}
