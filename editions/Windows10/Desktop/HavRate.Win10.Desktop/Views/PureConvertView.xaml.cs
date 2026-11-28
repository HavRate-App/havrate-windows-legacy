using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.Win10.Desktop.Helpers;

namespace HavRate.Win10.Desktop.Views
{
    public partial class PureConvertView : UserControl
    {
        private bool _syncing;

        public PureConvertView()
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

        public void SyncFromStore()
        {
            if (Store == null) return;
            _syncing = true;
            try
            {
                if (CoinInputBox.Text != Store.PureCoinText)
                {
                    CoinInputBox.Text = Store.PureCoinText;
                    CoinInputBox.CaretIndex = CoinInputBox.Text.Length;
                }
                TextBoxHint.SetPlaceholder(CoinInputBox, Store.PureCoinUnit.GetPlaceholder());

                if (RateInputBox.Text != Store.PureRateText)
                {
                    RateInputBox.Text = Store.PureRateText;
                    RateInputBox.CaretIndex = RateInputBox.Text.Length;
                }

                UnitNoneBtn.IsChecked = Store.PureCoinUnit == CoinUnit.None;
                UnitKBtn.IsChecked = Store.PureCoinUnit == CoinUnit.K;
                UnitMBtn.IsChecked = Store.PureCoinUnit == CoinUnit.M;
                UnitBBtn.IsChecked = Store.PureCoinUnit == CoinUnit.B;

                string suffix = Store.PureCoinUnit.GetSuffix();
                UnitBadgeBorder.Visibility = string.IsNullOrEmpty(suffix) ? Visibility.Collapsed : Visibility.Visible;
                UnitBadgeText.Text = suffix;

                AutoDetectHintText.Visibility = Store.AutoDetectCoinUnit ? Visibility.Visible : Visibility.Collapsed;
                RateErrorText.Visibility = Store.IsPureRateInvalid ? Visibility.Visible : Visibility.Collapsed;

                CalcState state = Store.PureCalcState;
                if (state.IsValid)
                {
                    RmbResultText.Text = "¥ " + state.RmbFormatted;
                    RmbResultText.SetResourceReference(TextBlock.ForegroundProperty, "Win10AccentTextBrush");
                    StatusHintText.Visibility = Visibility.Collapsed;
                    RemarkPreviewBox.Visibility = Visibility.Visible;
                    RemarkPreviewText.Text = state.Remark;
                    CopyResultButton.IsEnabled = true;
                    CopyRemarkButton.IsEnabled = true;
                }
                else if (state.IsError)
                {
                    RmbResultText.Text = "输入有误";
                    RmbResultText.SetResourceReference(TextBlock.ForegroundProperty, "Win10DangerBrush");
                    StatusHintText.Visibility = Visibility.Visible;
                    StatusHintText.Text = state.ErrorMessage;
                    RemarkPreviewBox.Visibility = Visibility.Collapsed;
                    CopyResultButton.IsEnabled = false;
                    CopyRemarkButton.IsEnabled = false;
                }
                else
                {
                    RmbResultText.Text = "—";
                    RmbResultText.SetResourceReference(TextBlock.ForegroundProperty, "Win10TextMutedBrush");
                    StatusHintText.Visibility = Visibility.Visible;
                    StatusHintText.Text = "请输入哈夫币数量与比例";
                    RemarkPreviewBox.Visibility = Visibility.Collapsed;
                    CopyResultButton.IsEnabled = false;
                    CopyRemarkButton.IsEnabled = false;
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        public void CopyPrimary()
        {
            CalcState state = Store.PureCalcState;
            if (!state.IsValid) return;
            if (ClipboardHelper.CopyText(state.RmbFormatted))
            {
                Store.RecordHistory(state.RmbFormatted, state.Remark);
                if (App.MainShell != null) App.MainShell.ShowToast("已复制金额：¥ " + state.RmbFormatted);
            }
        }

        public void CopyRemark()
        {
            CalcState state = Store.PureCalcState;
            if (!state.IsValid) return;
            if (ClipboardHelper.CopyText(state.Remark))
            {
                Store.RecordHistory(state.RmbFormatted, state.Remark);
                if (App.MainShell != null) App.MainShell.ShowToast("已复制备注");
            }
        }

        public void ResetCurrent()
        {
            Store.ResetPure();
            if (App.MainShell != null) App.MainShell.ShowToast("已重置纯币折算");
        }

        private void CoinInputBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncing) return;
            Store.UpdatePureCoinInput(CoinInputBox.Text);
        }

        private void RateInputBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncing) return;
            Store.UpdatePureRate(RateInputBox.Text);
        }

        private void UnitButton_Click(object sender, RoutedEventArgs e)
        {
            if (_syncing) return;
            var btn = sender as ToggleButton;
            string tag = btn != null ? btn.Tag as string : null;
            if (string.IsNullOrEmpty(tag)) return;
            Store.SelectPureCoinUnit(EnumExtensions.ParseCoinUnit(tag, CoinUnit.M));
        }

        private void CopyResultButton_Click(object sender, RoutedEventArgs e)
        {
            CopyPrimary();
        }

        private void CopyRemarkButton_Click(object sender, RoutedEventArgs e)
        {
            CopyRemark();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            ResetCurrent();
        }
    }
}
