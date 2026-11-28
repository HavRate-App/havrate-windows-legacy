using System;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.Win10.UWP.Helpers;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace HavRate.Win10.UWP.Views
{
    public sealed partial class SettingsPage : Page
    {
        private readonly HavocStore _store = App.Store;
        private readonly ToastService _toast = App.Toast;
        private bool _isSyncing;
        private bool _isDialogOpen;

        public SettingsPage()
        {
            InitializeComponent();
            Loaded += Page_Loaded;
            Unloaded += Page_Unloaded;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            _store.StateChanged += Store_StateChanged;
            SyncFromStore();
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            _store.StateChanged -= Store_StateChanged;
        }

        private void Store_StateChanged(object sender, EventArgs e)
        {
            SyncFromStore();
        }

        private void SettingsScrollViewer_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            double available = Math.Max(0, Math.Floor(e.NewSize.Width) - ViewportGrid.Padding.Left - ViewportGrid.Padding.Right);
            if (available > 0) ContentStack.Width = Math.Min(available, 840);
        }

        private void StartPageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isSyncing) _store.SetStartPage(StartPageCombo.SelectedIndex == 1 ? StartPageOption.Advanced : StartPageOption.Pure);
        }

        private void DefaultRateBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isSyncing) return;
            int caret = DefaultRateBox.SelectionStart;
            _store.SetDefaultRate(DefaultRateBox.Text);
            if (DefaultRateBox.Text != _store.DefaultRateText)
            {
                _isSyncing = true;
                DefaultRateBox.Text = _store.DefaultRateText;
                DefaultRateBox.SelectionStart = Math.Min(caret, DefaultRateBox.Text.Length);
                _isSyncing = false;
            }
        }

        private void ClearDefaultRateButton_Click(object sender, RoutedEventArgs e)
        {
            _store.SetDefaultRate(string.Empty);
        }

        private void DefaultUnitCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncing) return;
            CoinUnit unit = CoinUnit.M;
            switch (DefaultUnitCombo.SelectedIndex)
            {
                case 0: unit = CoinUnit.None; break;
                case 1: unit = CoinUnit.K; break;
                case 3: unit = CoinUnit.B; break;
            }
            _store.SetDefaultCoinUnit(unit);
        }

        private void DefaultPriceBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var tb = sender as TextBox;
            if (_isSyncing || tb == null) return;
            int caret = tb.SelectionStart;
            string expected;
            if (tb == DefaultABigPriceBox) { _store.SetDefaultABigAmmoPrice(tb.Text); expected = _store.DefaultABigAmmoPriceText; }
            else if (tb == DefaultTier6PriceBox) { _store.SetDefaultTier6ArmorPrice(tb.Text); expected = _store.DefaultTier6ArmorPriceText; }
            else { _store.SetDefaultRedAmmoPrice(tb.Text); expected = _store.DefaultRedAmmoPriceText; }

            if (tb.Text != expected)
            {
                _isSyncing = true;
                tb.Text = expected;
                tb.SelectionStart = Math.Min(caret, tb.Text.Length);
                _isSyncing = false;
            }
        }

        private void PrecisionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncing) return;
            AmountPrecision p = AmountPrecision.TwoDecimals;
            if (PrecisionCombo.SelectedIndex == 1) p = AmountPrecision.OneDecimal;
            else if (PrecisionCombo.SelectedIndex == 2) p = AmountPrecision.Integer;
            _store.SetAmountPrecision(p);
        }

        private void RoundingCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncing) return;
            AmountRounding r = AmountRounding.HalfUp;
            if (RoundingCombo.SelectedIndex == 1) r = AmountRounding.Floor;
            else if (RoundingCombo.SelectedIndex == 2) r = AmountRounding.Ceiling;
            _store.SetAmountRounding(r);
        }

        private void SeparatorCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncing) return;
            RemarkSeparator sep = RemarkSeparator.Pipe;
            if (SeparatorCombo.SelectedIndex == 1) sep = RemarkSeparator.Slash;
            else if (SeparatorCombo.SelectedIndex == 2) sep = RemarkSeparator.Space;
            else if (SeparatorCombo.SelectedIndex == 3) sep = RemarkSeparator.Newline;
            _store.SetRemarkSeparator(sep);
        }

        private void IncludePriceToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (!_isSyncing) _store.SetIncludeSpecialItemPriceInRemark(IncludePriceToggle.IsOn);
        }

        private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncing) return;
            ThemeMode mode = ThemeMode.System;
            if (ThemeCombo.SelectedIndex == 1) mode = ThemeMode.Light;
            else if (ThemeCombo.SelectedIndex == 2) mode = ThemeMode.Dark;
            _store.SetThemeMode(mode);
        }

        private void DefaultLayerToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_isSyncing) return;
            if (sender == LayerSkinsToggle) _store.SetDefaultShowSkinsLayer(LayerSkinsToggle.IsChecked == true);
            else if (sender == LayerSafeBoxToggle) _store.SetDefaultShowSafeBoxLayer(LayerSafeBoxToggle.IsChecked == true);
            else if (sender == LayerBaseToggle) _store.SetDefaultShowBaseLayer(LayerBaseToggle.IsChecked == true);
            else if (sender == LayerSpecialToggle) _store.SetDefaultShowSpecialItemsLayer(LayerSpecialToggle.IsChecked == true);
        }

        private void AutoSaveHistoryToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (!_isSyncing) _store.SetAutoSaveHistory(AutoSaveHistoryToggle.IsOn);
        }

        private void HistoryLimitCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncing) return;
            int limit = HavocStore.DefaultHistoryLimit;
            if (HistoryLimitCombo.SelectedIndex == 0) limit = 20;
            else if (HistoryLimitCombo.SelectedIndex == 2) limit = 100;
            _store.SetHistoryLimit(limit);
        }

        private async void ClearHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isDialogOpen || _store.HistoryEntries.Count == 0) return;
            _isDialogOpen = true;
            try
            {
                var dialog = new ContentDialog
                {
                    RequestedTheme = ActualTheme,
                    Title = "清空折算历史",
                    Content = "确定要清空全部 " + _store.HistoryEntries.Count + " 条折算历史吗？此操作不可撤销。",
                    PrimaryButtonText = "清空",
                    CloseButtonText = "取消",
                    DefaultButton = ContentDialogButton.Close
                };
                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    _store.ClearHistory();
                    _toast.Show("已清空折算历史", ToastKind.Informational);
                }
            }
            finally { _isDialogOpen = false; }
        }

        private async void ResetDefaultsButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isDialogOpen) return;
            _isDialogOpen = true;
            try
            {
                var dialog = new ContentDialog
                {
                    RequestedTheme = ActualTheme,
                    Title = "恢复默认设置",
                    Content = "将「设置」中的所有偏好恢复为默认值，不影响已保存的折算历史和实验室开关。",
                    PrimaryButtonText = "确定",
                    CloseButtonText = "取消",
                    DefaultButton = ContentDialogButton.Primary
                };
                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    _store.ResetDefaultSettings();
                    _toast.Show("已恢复默认设置");
                }
            }
            finally { _isDialogOpen = false; }
        }

        private void SyncFromStore()
        {
            _isSyncing = true;
            try
            {
                StartPageCombo.SelectedIndex = _store.StartPage == StartPageOption.Advanced ? 1 : 0;

                if (DefaultRateBox.Text != _store.DefaultRateText) DefaultRateBox.Text = _store.DefaultRateText;
                ClearDefaultRateButton.Visibility = string.IsNullOrEmpty(_store.DefaultRateText) ? Visibility.Collapsed : Visibility.Visible;
                DefaultRateErrorText.Visibility = _store.IsDefaultRateInvalid ? Visibility.Visible : Visibility.Collapsed;

                DefaultUnitCombo.SelectedIndex = _store.DefaultCoinUnit == CoinUnit.None ? 0
                    : _store.DefaultCoinUnit == CoinUnit.K ? 1
                    : _store.DefaultCoinUnit == CoinUnit.B ? 3 : 2;

                if (DefaultABigPriceBox.Text != _store.DefaultABigAmmoPriceText) DefaultABigPriceBox.Text = _store.DefaultABigAmmoPriceText;
                if (DefaultTier6PriceBox.Text != _store.DefaultTier6ArmorPriceText) DefaultTier6PriceBox.Text = _store.DefaultTier6ArmorPriceText;
                if (DefaultRedAmmoPriceBox.Text != _store.DefaultRedAmmoPriceText) DefaultRedAmmoPriceBox.Text = _store.DefaultRedAmmoPriceText;

                PrecisionCombo.SelectedIndex = _store.AmountPrecision == AmountPrecision.OneDecimal ? 1
                    : _store.AmountPrecision == AmountPrecision.Integer ? 2 : 0;

                RoundingCombo.SelectedIndex = _store.AmountRounding == AmountRounding.Floor ? 1
                    : _store.AmountRounding == AmountRounding.Ceiling ? 2 : 0;

                SeparatorCombo.SelectedIndex = _store.RemarkSeparator == RemarkSeparator.Slash ? 1
                    : _store.RemarkSeparator == RemarkSeparator.Space ? 2
                    : _store.RemarkSeparator == RemarkSeparator.Newline ? 3 : 0;

                CalcState sample = _store.SettingsSampleCalcState;
                if (sample.IsValid)
                {
                    SampleCalcText.Text = "示例（53.05M 按 1:53）：¥" + sample.RmbFormatted;
                    SampleRemarkText.Text = sample.Remark ?? string.Empty;
                }

                IncludePriceToggle.IsOn = _store.IncludeSpecialItemPriceInRemark;
                ThemeCombo.SelectedIndex = _store.ThemeMode == ThemeMode.Light ? 1
                    : _store.ThemeMode == ThemeMode.Dark ? 2 : 0;

                LayerSkinsToggle.IsChecked = _store.DefaultShowSkinsLayer;
                LayerSafeBoxToggle.IsChecked = _store.DefaultShowSafeBoxLayer;
                LayerBaseToggle.IsChecked = _store.DefaultShowBaseLayer;
                LayerSpecialToggle.IsChecked = _store.DefaultShowSpecialItemsLayer;

                AutoSaveHistoryToggle.IsOn = _store.AutoSaveHistory;
                HistoryLimitCombo.SelectedIndex = _store.HistoryLimit == 20 ? 0 : _store.HistoryLimit == 100 ? 2 : 1;

                int historyCount = _store.HistoryEntries.Count;
                ClearHistoryButton.Content = historyCount == 0 ? "清空历史" : ("清空历史 (" + historyCount + ")");
                ClearHistoryButton.IsEnabled = historyCount > 0;

                RuntimeArchText.Text = UwpSettingsStorage.ArchitectureLabel;
            }
            finally
            {
                _isSyncing = false;
            }
        }
    }
}
