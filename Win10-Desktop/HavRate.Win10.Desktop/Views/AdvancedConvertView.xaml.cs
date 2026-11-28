using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using HavRate.Core.Engine;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.Win10.Desktop.Controls;
using HavRate.Win10.Desktop.Helpers;

namespace HavRate.Win10.Desktop.Views
{
    public partial class AdvancedConvertView : UserControl
    {
        private bool _syncing;
        private bool _selectorsInitialized;

        public AdvancedConvertView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private HavocStore Store { get { return App.Store; } }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            InitSelectorsOnce();
            if (Store != null)
            {
                Store.StateChanged -= OnStoreStateChanged;
                Store.StateChanged += OnStoreStateChanged;
                SyncFromStore();
            }
            UpdateResponsiveLayout(ActualWidth);
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (Store != null)
            {
                Store.StateChanged -= OnStoreStateChanged;
            }
        }

        private void InitSelectorsOnce()
        {
            if (_selectorsInitialized || Store == null) return;
            _selectorsInitialized = true;

            SafeSlotsSelector.SetOptions(new[]
            {
                new LevelOption(2, "2格"),
                new LevelOption(4, "4格"),
                new LevelOption(6, "6格"),
                new LevelOption(9, "9格")
            }, Store.SafeSlots);
            SafeSlotsSelector.SelectionChanged += (s, v) => { if (!_syncing && v.HasValue) Store.SafeSlots = v.Value; };

            var levels1To7 = new[]
            {
                new LevelOption(1, "1级"), new LevelOption(2, "2级"), new LevelOption(3, "3级"),
                new LevelOption(4, "4级"), new LevelOption(5, "5级"), new LevelOption(6, "6级"),
                new LevelOption(7, "7级")
            };
            StaminaSelector.SetOptions(levels1To7, Store.StaminaLevel);
            StaminaSelector.SelectionChanged += (s, v) => { if (!_syncing && v.HasValue) Store.StaminaLevel = v.Value; };

            WeightSelector.SetOptions(levels1To7, Store.WeightLevel);
            WeightSelector.SelectionChanged += (s, v) => { if (!_syncing && v.HasValue) Store.WeightLevel = v.Value; };

            var optionalLevels1To3 = new[]
            {
                new LevelOption(null, "未记录"),
                new LevelOption(1, "1级"), new LevelOption(2, "2级"), new LevelOption(3, "3级")
            };
            DivingSelector.SetOptions(optionalLevels1To3, Store.DivingCenterLevel);
            DivingSelector.SelectionChanged += (s, v) => { if (!_syncing) Store.DivingCenterLevel = v; };

            DecontaminationSelector.SetOptions(optionalLevels1To3, Store.DecontaminationLevel);
            DecontaminationSelector.SelectionChanged += (s, v) => { if (!_syncing) Store.DecontaminationLevel = v; };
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
                SyncTextBox(CoinInputBox, Store.CoinText);
                TextBoxHint.SetPlaceholder(CoinInputBox, Store.CoinUnit.GetPlaceholder());
                SyncTextBox(RateInputBox, Store.RateText);

                UnitNoneBtn.IsChecked = Store.CoinUnit == CoinUnit.None;
                UnitKBtn.IsChecked = Store.CoinUnit == CoinUnit.K;
                UnitMBtn.IsChecked = Store.CoinUnit == CoinUnit.M;
                UnitBBtn.IsChecked = Store.CoinUnit == CoinUnit.B;

                string suffix = Store.CoinUnit.GetSuffix();
                UnitBadgeBorder.Visibility = string.IsNullOrEmpty(suffix) ? Visibility.Collapsed : Visibility.Visible;
                UnitBadgeText.Text = suffix;

                AutoDetectHintText.Visibility = Store.AutoDetectCoinUnit ? Visibility.Visible : Visibility.Collapsed;
                RateErrorText.Visibility = Store.IsAdvancedRateInvalid ? Visibility.Visible : Visibility.Collapsed;

                // Layer expanders
                SkinsExpander.IsExpanded = Store.ShowSkinsLayer;
                SafeBoxExpander.IsExpanded = Store.ShowSafeBoxLayer;
                BaseExpander.IsExpanded = Store.ShowBaseLayer;
                SpecialItemsExpander.IsExpanded = Store.ShowSpecialItemsLayer;

                // Skins header + rows
                var headerParts = new List<string> { "红皮" };
                if (Store.ShowSpecialGoldSkin) headerParts.Add("特殊金皮");
                if (Store.ShowGoldSkin) headerParts.Add("金皮");
                headerParts.Add("刀皮");
                SkinsHeaderText.Text = string.Join(" / ", headerParts);

                RedSkinToggle.IsChecked = Store.HasRedSkin;
                RedSkinSummaryText.Text = FormatSkinPreview(Store.HasRedSkin, Store.SelectedRedSkins);

                SpecialGoldSkinRow.Visibility = Store.ShowSpecialGoldSkin ? Visibility.Visible : Visibility.Collapsed;
                SpecialGoldSkinToggle.IsChecked = Store.HasSpecialGoldSkin;
                SpecialGoldSkinSummaryText.Text = FormatSkinPreview(Store.HasSpecialGoldSkin, Store.SelectedSpecialGoldSkins);

                GoldSkinRow.Visibility = Store.ShowGoldSkin ? Visibility.Visible : Visibility.Collapsed;
                GoldSkinToggle.IsChecked = Store.HasGoldSkin;
                GoldSkinSummaryText.Text = FormatSkinPreview(Store.HasGoldSkin, Store.SelectedGoldSkins);

                KnifeSkinToggle.IsChecked = Store.HasKnifeSkin;
                KnifeSkinSummaryText.Text = FormatSkinPreview(Store.HasKnifeSkin, Store.SelectedKnifeSkins);

                // SafeBox
                SafeSlotsSelector.SetSelectedValue(Store.SafeSlots);
                TrialCardToggle.IsChecked = Store.HasNineSlotTrialCard;
                TrialCardCountPanel.Visibility = Store.HasNineSlotTrialCard ? Visibility.Visible : Visibility.Collapsed;
                SyncTextBox(TrialCardCountBox, Store.NineSlotTrialCardCountText);

                // Base
                StaminaSelector.SetSelectedValue(Store.StaminaLevel);
                WeightSelector.SetSelectedValue(Store.WeightLevel);
                DivingSelector.SetSelectedValue(Store.DivingCenterLevel);
                DecontaminationSelector.SetSelectedValue(Store.DecontaminationLevel);

                // Special items
                ABigAmmoToggle.IsChecked = Store.HasABigAmmo;
                ABigAmmoInputs.Visibility = Store.HasABigAmmo ? Visibility.Visible : Visibility.Collapsed;
                SyncTextBox(ABigAmmoCountBox, Store.ABigAmmoCountText);
                SyncTextBox(ABigAmmoPriceBox, Store.ABigAmmoUnitPriceText);
                ABigAmmoSubtotalText.Text = FormatItemSubtotal(Store.HasABigAmmo, Store.ABigAmmoCountText, Store.ABigAmmoUnitPriceText);

                Tier6ArmorToggle.IsChecked = Store.HasTier6Armor;
                Tier6ArmorInputs.Visibility = Store.HasTier6Armor ? Visibility.Visible : Visibility.Collapsed;
                SyncTextBox(Tier6ArmorCountBox, Store.Tier6ArmorCountText);
                SyncTextBox(Tier6ArmorPriceBox, Store.Tier6ArmorUnitPriceText);
                Tier6ArmorSubtotalText.Text = FormatItemSubtotal(Store.HasTier6Armor, Store.Tier6ArmorCountText, Store.Tier6ArmorUnitPriceText);

                RedAmmoToggle.IsChecked = Store.HasRedAmmo;
                RedAmmoInputs.Visibility = Store.HasRedAmmo ? Visibility.Visible : Visibility.Collapsed;
                SyncTextBox(RedAmmoCountBox, Store.RedAmmoCountText);
                SyncTextBox(RedAmmoPriceBox, Store.RedAmmoUnitPriceText);
                RedAmmoSubtotalText.Text = FormatItemSubtotal(Store.HasRedAmmo, Store.RedAmmoCountText, Store.RedAmmoUnitPriceText);

                // Summary
                CalcState state = Store.AdvancedCalcState;
                if (state.IsValid)
                {
                    string money = "¥ " + state.RmbFormatted;
                    SideRmbText.Text = money;
                    SideRmbText.SetResourceReference(TextBlock.ForegroundProperty, "Win10AccentTextBrush");
                    SideBreakdownText.Text = !string.IsNullOrEmpty(state.BreakdownText) ? state.BreakdownText : string.Empty;
                    SideBreakdownText.Visibility = !string.IsNullOrEmpty(state.BreakdownText) ? Visibility.Visible : Visibility.Collapsed;
                    SideRemarkText.Text = state.Remark;

                    BottomRmbText.Text = money;
                    BottomRmbText.SetResourceReference(TextBlock.ForegroundProperty, "Win10AccentTextBrush");
                    BottomRemarkText.Text = state.Remark.Replace("\n", " · ");

                    SideCopyRemarkBtn.IsEnabled = true;
                    SideCopyAmountBtn.IsEnabled = true;
                    BottomCopyRemarkBtn.IsEnabled = true;
                    BottomCopyAmountBtn.IsEnabled = true;
                }
                else if (state.IsError)
                {
                    SideRmbText.Text = "输入有误";
                    SideRmbText.SetResourceReference(TextBlock.ForegroundProperty, "Win10DangerBrush");
                    SideBreakdownText.Text = state.ErrorMessage;
                    SideBreakdownText.Visibility = Visibility.Visible;
                    SideRemarkText.Text = state.ErrorMessage;

                    BottomRmbText.Text = "输入有误";
                    BottomRmbText.SetResourceReference(TextBlock.ForegroundProperty, "Win10DangerBrush");
                    BottomRemarkText.Text = state.ErrorMessage;

                    SideCopyRemarkBtn.IsEnabled = false;
                    SideCopyAmountBtn.IsEnabled = false;
                    BottomCopyRemarkBtn.IsEnabled = false;
                    BottomCopyAmountBtn.IsEnabled = false;
                }
                else
                {
                    SideRmbText.Text = "—";
                    SideRmbText.SetResourceReference(TextBlock.ForegroundProperty, "Win10TextMutedBrush");
                    SideBreakdownText.Visibility = Visibility.Collapsed;
                    SideRemarkText.Text = "填写哈夫币数量与比例后自动生成";

                    BottomRmbText.Text = "—";
                    BottomRmbText.SetResourceReference(TextBlock.ForegroundProperty, "Win10TextMutedBrush");
                    BottomRemarkText.Text = "填写哈夫币数量与比例后自动生成";

                    SideCopyRemarkBtn.IsEnabled = false;
                    SideCopyAmountBtn.IsEnabled = false;
                    BottomCopyRemarkBtn.IsEnabled = false;
                    BottomCopyAmountBtn.IsEnabled = false;
                }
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

        private static string FormatSkinPreview(bool enabled, IList<string> selected)
        {
            if (!enabled) return "未开启";
            if (selected == null || selected.Count == 0) return "已开启（未指定款式）";
            return string.Join("、", selected);
        }

        private string FormatItemSubtotal(bool enabled, string countText, string priceText)
        {
            if (!enabled) return string.Empty;
            ExactDecimal sub = HavocCalculator.CalcSpecialItemSubtotal(enabled, countText, priceText);
            if (!sub.IsPositive) return string.Empty;
            return "+ ¥" + HavocCalculator.CleanString(sub);
        }

        private void Root_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateResponsiveLayout(e.NewSize.Width);
        }

        private void UpdateResponsiveLayout(double width)
        {
            bool wide = width >= 820;
            SideSummaryPane.Visibility = wide ? Visibility.Visible : Visibility.Collapsed;
            SideSummaryColumn.Width = wide ? new GridLength(320) : new GridLength(0);
            BottomSummaryBar.Visibility = wide ? Visibility.Collapsed : Visibility.Visible;
        }

        public void CopyAmount()
        {
            CalcState state = Store.AdvancedCalcState;
            if (!state.IsValid) return;
            if (ClipboardHelper.CopyText(state.RmbFormatted))
            {
                Store.RecordHistory(state.RmbFormatted, state.Remark);
                if (App.MainShell != null) App.MainShell.ShowToast("已复制金额：¥ " + state.RmbFormatted);
            }
        }

        public void CopyRemark()
        {
            CalcState state = Store.AdvancedCalcState;
            if (!state.IsValid) return;
            if (ClipboardHelper.CopyText(state.Remark))
            {
                Store.RecordHistory(state.RmbFormatted, state.Remark);
                if (App.MainShell != null) App.MainShell.ShowToast("已复制完整备注");
            }
        }

        public void ResetCurrent()
        {
            Store.ResetAdvanced();
            if (App.MainShell != null) App.MainShell.ShowToast("已重置进阶折算");
        }

        private void OpenSkinDialog(SkinCategory category)
        {
            var dlg = new SkinSelectWindow(Store, category)
            {
                Owner = Window.GetWindow(this)
            };
            dlg.ShowDialog();
            SyncFromStore();
        }

        private void CoinInputBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncing) return;
            Store.UpdateAdvancedCoinInput(CoinInputBox.Text);
        }

        private void RateInputBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncing) return;
            Store.UpdateAdvancedRate(RateInputBox.Text);
        }

        private void UnitButton_Click(object sender, RoutedEventArgs e)
        {
            if (_syncing) return;
            var btn = sender as ToggleButton;
            string tag = btn != null ? btn.Tag as string : null;
            if (string.IsNullOrEmpty(tag)) return;
            Store.SelectAdvancedCoinUnit(EnumExtensions.ParseCoinUnit(tag, CoinUnit.M));
        }

        private void LayerExpander_Expanded(object sender, RoutedEventArgs e)
        {
            if (_syncing) return;
            if (ReferenceEquals(sender, SkinsExpander)) Store.ShowSkinsLayer = true;
            else if (ReferenceEquals(sender, SafeBoxExpander)) Store.ShowSafeBoxLayer = true;
            else if (ReferenceEquals(sender, BaseExpander)) Store.ShowBaseLayer = true;
            else if (ReferenceEquals(sender, SpecialItemsExpander)) Store.ShowSpecialItemsLayer = true;
        }

        private void LayerExpander_Collapsed(object sender, RoutedEventArgs e)
        {
            if (_syncing) return;
            if (ReferenceEquals(sender, SkinsExpander)) Store.ShowSkinsLayer = false;
            else if (ReferenceEquals(sender, SafeBoxExpander)) Store.ShowSafeBoxLayer = false;
            else if (ReferenceEquals(sender, BaseExpander)) Store.ShowBaseLayer = false;
            else if (ReferenceEquals(sender, SpecialItemsExpander)) Store.ShowSpecialItemsLayer = false;
        }

        private void SkinToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_syncing) return;
            if (ReferenceEquals(sender, RedSkinToggle)) Store.HasRedSkin = RedSkinToggle.IsChecked == true;
            else if (ReferenceEquals(sender, SpecialGoldSkinToggle)) Store.HasSpecialGoldSkin = SpecialGoldSkinToggle.IsChecked == true;
            else if (ReferenceEquals(sender, GoldSkinToggle)) Store.HasGoldSkin = GoldSkinToggle.IsChecked == true;
            else if (ReferenceEquals(sender, KnifeSkinToggle)) Store.HasKnifeSkin = KnifeSkinToggle.IsChecked == true;
        }

        private void SelectRedSkinBtn_Click(object sender, RoutedEventArgs e) { OpenSkinDialog(SkinCategory.Red); }
        private void SelectSpecialGoldSkinBtn_Click(object sender, RoutedEventArgs e) { OpenSkinDialog(SkinCategory.SpecialGold); }
        private void SelectGoldSkinBtn_Click(object sender, RoutedEventArgs e) { OpenSkinDialog(SkinCategory.Gold); }
        private void SelectKnifeSkinBtn_Click(object sender, RoutedEventArgs e) { OpenSkinDialog(SkinCategory.Knife); }

        private void TrialCardToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_syncing) return;
            Store.HasNineSlotTrialCard = TrialCardToggle.IsChecked == true;
        }

        private void TrialCardCountBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncing) return;
            Store.UpdateNineSlotTrialCardCount(TrialCardCountBox.Text);
        }

        private void SpecialItemToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_syncing) return;
            if (ReferenceEquals(sender, ABigAmmoToggle)) Store.HasABigAmmo = ABigAmmoToggle.IsChecked == true;
            else if (ReferenceEquals(sender, Tier6ArmorToggle)) Store.HasTier6Armor = Tier6ArmorToggle.IsChecked == true;
            else if (ReferenceEquals(sender, RedAmmoToggle)) Store.HasRedAmmo = RedAmmoToggle.IsChecked == true;
        }

        private void SpecialItemInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncing) return;
            if (ReferenceEquals(sender, ABigAmmoCountBox)) Store.UpdateABigAmmoCount(ABigAmmoCountBox.Text);
            else if (ReferenceEquals(sender, ABigAmmoPriceBox)) Store.UpdateABigAmmoUnitPrice(ABigAmmoPriceBox.Text);
            else if (ReferenceEquals(sender, Tier6ArmorCountBox)) Store.UpdateTier6ArmorCount(Tier6ArmorCountBox.Text);
            else if (ReferenceEquals(sender, Tier6ArmorPriceBox)) Store.UpdateTier6ArmorUnitPrice(Tier6ArmorPriceBox.Text);
            else if (ReferenceEquals(sender, RedAmmoCountBox)) Store.UpdateRedAmmoCount(RedAmmoCountBox.Text);
            else if (ReferenceEquals(sender, RedAmmoPriceBox)) Store.UpdateRedAmmoUnitPrice(RedAmmoPriceBox.Text);
        }

        private void CopyRemarkButton_Click(object sender, RoutedEventArgs e) { CopyRemark(); }
        private void CopyAmountButton_Click(object sender, RoutedEventArgs e) { CopyAmount(); }
        private void ResetButton_Click(object sender, RoutedEventArgs e) { ResetCurrent(); }
    }
}
