using System;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.Win10.UWP.Helpers;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;

namespace HavRate.Win10.UWP.Views
{
    public sealed partial class PureConvertPage : Page
    {
        private readonly HavocStore _store = App.Store;
        private readonly ToastService _toast = App.Toast;
        private bool _isSyncing;

        public PureConvertPage()
        {
            InitializeComponent();
            Loaded += Page_Loaded;
            Unloaded += Page_Unloaded;
            ActualThemeChanged += (s, e) => SyncFromStore();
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

        private void PureScrollViewer_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ViewportGrid.MinHeight = Math.Max(0, Math.Floor(e.NewSize.Height) - 1);
            double available = Math.Max(0, Math.Floor(e.NewSize.Width) - ViewportGrid.Padding.Left - ViewportGrid.Padding.Right);
            if (available <= 0) return;

            bool isWide = available >= 720;
            if (isWide)
            {
                LayoutRoot.Width = Math.Min(available, 920);
                LayoutRoot.ColumnSpacing = 20;
                LeftColumn.Width = new GridLength(1, GridUnitType.Star);
                RightColumn.Width = new GridLength(1, GridUnitType.Star);
                Grid.SetRow(ResultPane, 1);
                Grid.SetColumn(ResultPane, 1);
            }
            else
            {
                LayoutRoot.Width = Math.Min(available, 520);
                LayoutRoot.ColumnSpacing = 0;
                LeftColumn.Width = new GridLength(1, GridUnitType.Star);
                RightColumn.Width = new GridLength(0);
                Grid.SetRow(ResultPane, 2);
                Grid.SetColumn(ResultPane, 0);
            }
        }

        private void CoinTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isSyncing) return;
            int caret = CoinTextBox.SelectionStart;
            _store.UpdatePureCoinInput(CoinTextBox.Text);
            if (CoinTextBox.Text != _store.PureCoinText)
            {
                _isSyncing = true;
                CoinTextBox.Text = _store.PureCoinText;
                CoinTextBox.SelectionStart = Math.Min(caret, CoinTextBox.Text.Length);
                _isSyncing = false;
            }
        }

        private void CoinTextBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter)
            {
                RateTextBox.Focus(FocusState.Programmatic);
                e.Handled = true;
            }
        }

        private void RateTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isSyncing) return;
            int caret = RateTextBox.SelectionStart;
            _store.UpdatePureRate(RateTextBox.Text);
            if (RateTextBox.Text != _store.PureRateText)
            {
                _isSyncing = true;
                RateTextBox.Text = _store.PureRateText;
                RateTextBox.SelectionStart = Math.Min(caret, RateTextBox.Text.Length);
                _isSyncing = false;
            }
        }

        private void UnitButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isSyncing) return;
            if (sender == UnitNoneButton) _store.SelectPureCoinUnit(CoinUnit.None);
            else if (sender == UnitKButton) _store.SelectPureCoinUnit(CoinUnit.K);
            else if (sender == UnitMButton) _store.SelectPureCoinUnit(CoinUnit.M);
            else if (sender == UnitBButton) _store.SelectPureCoinUnit(CoinUnit.B);
        }

        private void CopyAmountButton_Click(object sender, RoutedEventArgs e)
        {
            CalcState state = _store.PureCalcState;
            if (!state.IsValid) return;
            ClipboardHelper.CopyText(state.RmbFormatted);
            _store.RecordHistory(state.RmbFormatted, state.Remark);
            _toast.Show(_store.AutoSaveHistory ? "已复制金额并保存到折算历史" : "已复制金额到剪贴板");
        }

        private void CopyRemarkButton_Click(object sender, RoutedEventArgs e)
        {
            CalcState state = _store.PureCalcState;
            if (!state.IsValid) return;
            ClipboardHelper.CopyText(state.Remark);
            _store.RecordHistory(state.RmbFormatted, state.Remark);
            _toast.Show(_store.AutoSaveHistory ? "已复制备注并保存到折算历史" : "已复制备注到剪贴板");
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            _store.ResetPure();
            _toast.Show("已重置纯币折算", ToastKind.Informational);
        }

        private void SyncFromStore()
        {
            _isSyncing = true;
            try
            {
                if (CoinTextBox.Text != _store.PureCoinText) CoinTextBox.Text = _store.PureCoinText;
                CoinTextBox.PlaceholderText = _store.AutoDetectCoinUnit && _store.PureCoinUnit == CoinUnit.None
                    ? "输入哈夫币数量（如 53M）"
                    : "输入哈夫币数量（" + _store.PureCoinUnit.GetPlaceholder() + "）";

                string suffix = _store.PureCoinUnit.GetSuffix();
                UnitSuffixBadge.Visibility = string.IsNullOrEmpty(suffix) ? Visibility.Collapsed : Visibility.Visible;
                UnitSuffixBadgeText.Text = "单位：" + suffix;

                UnitNoneButton.IsChecked = _store.PureCoinUnit == CoinUnit.None;
                UnitKButton.IsChecked = _store.PureCoinUnit == CoinUnit.K;
                UnitMButton.IsChecked = _store.PureCoinUnit == CoinUnit.M;
                UnitBButton.IsChecked = _store.PureCoinUnit == CoinUnit.B;

                if (RateTextBox.Text != _store.PureRateText) RateTextBox.Text = _store.PureRateText;

                bool rateInvalid = _store.IsPureRateInvalid;
                RateErrorText.Visibility = rateInvalid ? Visibility.Visible : Visibility.Collapsed;
                RateFieldLabel.Foreground = ThemeHelper.GetThemeBrush(
                    this,
                    rateInvalid ? "Win10DangerBrush" : "SystemControlForegroundBaseMediumBrush");

                CalcState calc = _store.PureCalcState;
                if (calc.IsValid)
                {
                    AmountReadoutText.Text = "¥" + calc.RmbFormatted;
                    AmountReadoutText.Foreground = ThemeHelper.GetThemeBrush(this, "SystemControlForegroundAccentBrush");
                    CalcErrorText.Visibility = Visibility.Collapsed;
                    RemarkPreviewBox.Visibility = Visibility.Visible;
                    RemarkPreviewText.Text = calc.Remark ?? string.Empty;
                    CopyAmountButton.IsEnabled = true;
                    CopyRemarkButton.IsEnabled = true;
                }
                else
                {
                    AmountReadoutText.Text = "¥--";
                    AmountReadoutText.Foreground = ThemeHelper.GetThemeBrush(this, "SystemControlForegroundBaseMediumLowBrush");
                    RemarkPreviewBox.Visibility = Visibility.Collapsed;
                    CopyAmountButton.IsEnabled = false;
                    CopyRemarkButton.IsEnabled = false;

                    if (calc.IsError && !string.IsNullOrEmpty(calc.ErrorMessage))
                    {
                        CalcErrorText.Text = calc.ErrorMessage;
                        CalcErrorText.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        CalcErrorText.Visibility = Visibility.Collapsed;
                    }
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }
    }
}
