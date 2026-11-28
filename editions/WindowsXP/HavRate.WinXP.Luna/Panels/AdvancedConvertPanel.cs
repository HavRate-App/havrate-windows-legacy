using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HavRate.Core.Engine;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.WinXP.Luna.Controls;
using HavRate.WinXP.Luna.Forms;

namespace HavRate.WinXP.Luna.Panels
{
    public sealed class AdvancedConvertPanel : UserControl
    {
        private readonly HavocStore _store;
        private readonly Action<string> _toast;
        private readonly TextBox _coinBox;
        private readonly TextBox _rateBox;
        private readonly LunaButton[] _unitButtons;
        private readonly CoinUnit[] _units = EnumExtensions.AllCoinUnits;
        private readonly Label _rateErr;

        // Skins
        private readonly CheckBox _cbRed, _cbSpecGold, _cbGold, _cbKnife;
        private readonly Label _lblRed, _lblSpecGold, _lblGold, _lblKnife;
        private readonly Panel _rowSpecGold, _rowGold;

        // SafeBox
        private readonly ComboBox _cbSafeSlots;
        private readonly CheckBox _cbTrialCard;
        private readonly TextBox _tbTrialCardCount;

        // Base
        private readonly ComboBox _cbStamina, _cbWeight, _cbDiving, _cbDecontam;

        // Special Items
        private readonly CheckBox _cbABig, _cbTier6, _cbRedAmmo;
        private readonly TextBox _tbABigCnt, _tbABigPrice, _tbTier6Cnt, _tbTier6Price, _tbRedCnt, _tbRedPrice;
        private readonly Label _lblABigSub, _lblTier6Sub, _lblRedSub;

        // Summary Bar (Docked Bottom)
        private readonly Label _rmbLabel;
        private readonly Label _breakdownLabel;
        private readonly TextBox _remarkPreview;
        private readonly LunaButton _copyRemarkBtn;
        private readonly LunaButton _copyAmountBtn;
        private bool _syncing;

        public AdvancedConvertPanel(HavocStore store, Action<string> toast)
        {
            _store = store;
            _toast = toast;

            Dock = DockStyle.Fill;
            BackColor = LunaTheme.CanvasBeige;
            Font = LunaTheme.UiFont(9f);

            // Bottom Sticky XP Result Bar
            var bottomBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 112,
                BackColor = Color.FromArgb(0xE1, 0xDD, 0xCA),
                Padding = new Padding(14, 8, 14, 8)
            };
            bottomBar.Paint += (s, e) =>
            {
                using (var pen = new Pen(LunaTheme.BorderWarm)) e.Graphics.DrawLine(pen, 0, 0, bottomBar.Width, 0);
            };

            _rmbLabel = new Label { Text = "—", Font = LunaTheme.UiFont(17f, FontStyle.Bold), ForeColor = LunaTheme.LunaBlueDark, AutoSize = true, Location = new Point(14, 8) };
            _breakdownLabel = new Label { Text = "", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(180, 16) };
            _remarkPreview = new TextBox
            {
                Location = new Point(14, 42),
                Size = new Size(470, 58),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _copyRemarkBtn = new LunaButton { Text = "复制完整备注", IsPrimary = true, Width = 128, Height = 28, Location = new Point(494, 42), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _copyRemarkBtn.Click += (s, e) => CopyRemark();
            _copyAmountBtn = new LunaButton { Text = "仅复制金额", Width = 128, Height = 26, Location = new Point(494, 74), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _copyAmountBtn.Click += (s, e) => CopyAmount();

            bottomBar.Controls.AddRange(new Control[] { _rmbLabel, _breakdownLabel, _remarkPreview, _copyRemarkBtn, _copyAmountBtn });

            // Main scrollable form
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = LunaTheme.CanvasBeige, Padding = new Padding(16, 12, 16, 16) };

            var title = new Label { Text = "进阶折算", Font = LunaTheme.UiFont(13f, FontStyle.Bold), ForeColor = LunaTheme.LunaBlueDark, AutoSize = true, Location = new Point(16, 12) };
            var sub = new Label { Text = "配置皮肤、保险、特勤处与特殊物品", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(16, 36) };
            var resetBtn = new LunaButton { Text = "重置全部", Width = 86, Location = new Point(550, 14) };
            resetBtn.Click += (s, e) => ResetCurrent();

            var flow = new FlowLayoutPanel
            {
                Location = new Point(16, 62),
                Width = 626,
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = LunaTheme.CanvasBeige
            };

            // 1. Coin + Rate
            var gCore = MakeGroup("哈夫币与折算比例", 620, 126);
            gCore.Controls.Add(new Label { Text = "数量：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 26) });
            _coinBox = new TextBox { Location = new Point(62, 22), Width = 156 };
            _coinBox.TextChanged += (s, e) => { if (!_syncing) _store.UpdateAdvancedCoinInput(_coinBox.Text); };
            gCore.Controls.Add(_coinBox);

            _unitButtons = new LunaButton[_units.Length];
            int ux = 228;
            for (int i = 0; i < _units.Length; i++)
            {
                CoinUnit captured = _units[i];
                var b = new LunaButton { Text = captured.GetButtonLabel(), Width = i == 0 ? 48 : 74, Height = 24, Location = new Point(ux, 21) };
                b.Click += (s, e) => { if (!_syncing) _store.SelectAdvancedCoinUnit(captured); };
                _unitButtons[i] = b;
                gCore.Controls.Add(b);
                ux += b.Width + 6;
            }

            gCore.Controls.Add(new Label { Text = "比例  1 :", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 62) });
            _rateBox = new TextBox { Location = new Point(78, 58), Width = 140 };
            _rateBox.TextChanged += (s, e) => { if (!_syncing) _store.UpdateAdvancedRate(_rateBox.Text); };
            gCore.Controls.Add(_rateBox);
            gCore.Controls.Add(new Label { Text = "万", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(224, 62) });

            _rateErr = new Label { Text = "比例必须大于 0", ForeColor = LunaTheme.DangerRed, AutoSize = true, Location = new Point(260, 62), Visible = false };
            gCore.Controls.Add(_rateErr);
            flow.Controls.Add(gCore);

            // 2. Skins
            var gSkins = MakeGroup("皮肤配置（支持 40 款图鉴多选）", 620, 148);
            gSkins.AutoSize = true;
            var skinFlow = new FlowLayoutPanel { Location = new Point(12, 20), Width = 596, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            skinFlow.Controls.Add(BuildSkinRow("红皮", SkinCategory.Red, out _cbRed, out _lblRed));
            _rowSpecGold = BuildSkinRow("特殊金皮", SkinCategory.SpecialGold, out _cbSpecGold, out _lblSpecGold);
            skinFlow.Controls.Add(_rowSpecGold);
            _rowGold = BuildSkinRow("金皮", SkinCategory.Gold, out _cbGold, out _lblGold);
            skinFlow.Controls.Add(_rowGold);
            skinFlow.Controls.Add(BuildSkinRow("刀皮", SkinCategory.Knife, out _cbKnife, out _lblKnife));
            gSkins.Controls.Add(skinFlow);
            flow.Controls.Add(gSkins);

            // 3. SafeBox & Base
            var gBase = MakeGroup("保险与特勤处", 620, 134);
            gBase.Controls.Add(new Label { Text = "保险格数：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 28) });
            _cbSafeSlots = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(84, 24), Width = 88 };
            _cbSafeSlots.Items.AddRange(new object[] { "2格", "4格", "6格", "9格" });
            _cbSafeSlots.SelectedIndexChanged += (s, e) =>
            {
                if (_syncing) return;
                int[] map = { 2, 4, 6, 9 };
                if (_cbSafeSlots.SelectedIndex >= 0 && _cbSafeSlots.SelectedIndex < map.Length) _store.SafeSlots = map[_cbSafeSlots.SelectedIndex];
            };
            gBase.Controls.Add(_cbSafeSlots);

            _cbTrialCard = new CheckBox { Text = "9格体验卡", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(196, 26) };
            _cbTrialCard.CheckedChanged += (s, e) => { if (!_syncing) _store.HasNineSlotTrialCard = _cbTrialCard.Checked; };
            _tbTrialCardCount = new TextBox { Location = new Point(292, 24), Width = 62, TextAlign = HorizontalAlignment.Right };
            _tbTrialCardCount.TextChanged += (s, e) => { if (!_syncing) _store.UpdateNineSlotTrialCardCount(_tbTrialCardCount.Text); };
            gBase.Controls.Add(_cbTrialCard);
            gBase.Controls.Add(_tbTrialCardCount);
            gBase.Controls.Add(new Label { Text = "张（可选）", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(360, 28) });

            gBase.Controls.Add(new Label { Text = "体力(训练中心)：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 64) });
            _cbStamina = MakeLevelCombo(122, 60, 1, 7, false);
            _cbStamina.SelectedIndexChanged += (s, e) => { if (!_syncing && _cbStamina.SelectedIndex >= 0) _store.StaminaLevel = _cbStamina.SelectedIndex + 1; };
            gBase.Controls.Add(_cbStamina);

            gBase.Controls.Add(new Label { Text = "负重(靶场)：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(250, 64) });
            _cbWeight = MakeLevelCombo(336, 60, 1, 7, false);
            _cbWeight.SelectedIndexChanged += (s, e) => { if (!_syncing && _cbWeight.SelectedIndex >= 0) _store.WeightLevel = _cbWeight.SelectedIndex + 1; };
            gBase.Controls.Add(_cbWeight);

            gBase.Controls.Add(new Label { Text = "潜水中心：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 98) });
            _cbDiving = MakeLevelCombo(122, 94, 1, 3, true);
            _cbDiving.SelectedIndexChanged += (s, e) => { if (!_syncing) _store.DivingCenterLevel = _cbDiving.SelectedIndex > 0 ? (int?)_cbDiving.SelectedIndex : null; };
            gBase.Controls.Add(_cbDiving);

            gBase.Controls.Add(new Label { Text = "洗消舱：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(250, 98) });
            _cbDecontam = MakeLevelCombo(336, 94, 1, 3, true);
            _cbDecontam.SelectedIndexChanged += (s, e) => { if (!_syncing) _store.DecontaminationLevel = _cbDecontam.SelectedIndex > 0 ? (int?)_cbDecontam.SelectedIndex : null; };
            gBase.Controls.Add(_cbDecontam);

            flow.Controls.Add(gBase);

            // 4. Special Items
            var gSpecial = MakeGroup("特殊物品（自动累加至总价）", 620, 128);
            BuildSpecialRow(gSpecial, 24, "A大子弹", "发", "元/发", out _cbABig, out _tbABigCnt, out _tbABigPrice, out _lblABigSub,
                v => _store.HasABigAmmo = v, _store.UpdateABigAmmoCount, _store.UpdateABigAmmoUnitPrice);
            BuildSpecialRow(gSpecial, 58, "六套", "套", "元/套", out _cbTier6, out _tbTier6Cnt, out _tbTier6Price, out _lblTier6Sub,
                v => _store.HasTier6Armor = v, _store.UpdateTier6ArmorCount, _store.UpdateTier6ArmorUnitPrice);
            BuildSpecialRow(gSpecial, 92, "红弹", "组", "元/组", out _cbRedAmmo, out _tbRedCnt, out _tbRedPrice, out _lblRedSub,
                v => _store.HasRedAmmo = v, _store.UpdateRedAmmoCount, _store.UpdateRedAmmoUnitPrice);
            flow.Controls.Add(gSpecial);

            scroll.Controls.AddRange(new Control[] { title, sub, resetBtn, flow });
            Controls.Add(scroll);
            Controls.Add(bottomBar);

            _store.StateChanged += (s, e) => SyncFromStore();
            SyncFromStore();
        }

        private static GroupBox MakeGroup(string title, int w, int h)
        {
            return new GroupBox
            {
                Text = title,
                ForeColor = LunaTheme.LunaBlueDark,
                BackColor = LunaTheme.CanvasBeige,
                Size = new Size(w, h),
                Margin = new Padding(0, 0, 0, 10),
                Padding = new Padding(8)
            };
        }

        private static ComboBox MakeLevelCombo(int x, int y, int min, int max, bool includeNone)
        {
            var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(x, y), Width = 96 };
            if (includeNone) cb.Items.Add("未记录");
            for (int i = min; i <= max; i++) cb.Items.Add(i + "级");
            return cb;
        }

        private Panel BuildSkinRow(string label, SkinCategory cat, out CheckBox cb, out Label summary)
        {
            var row = new Panel { Width = 588, Height = 30, Margin = new Padding(0, 2, 0, 2) };
            cb = new CheckBox { Text = label, ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(2, 6) };
            CheckBox localCb = cb;
            cb.CheckedChanged += (s, e) => { if (!_syncing) _store.SetHasSkin(localCb.Checked, cat); };

            summary = new Label { Location = new Point(100, 7), Size = new Size(406, 18), ForeColor = LunaTheme.TextSecondary, AutoEllipsis = true };
            var btn = new LunaButton { Text = "选择...", Width = 72, Height = 24, Location = new Point(512, 3) };
            btn.Click += (s, e) =>
            {
                using (var dlg = new SkinSelectForm(_store, cat))
                {
                    dlg.ShowDialog(FindForm());
                }
                SyncFromStore();
            };

            row.Controls.AddRange(new Control[] { cb, summary, btn });
            return row;
        }

        private void BuildSpecialRow(
            GroupBox parent, int y, string name, string unit, string priceUnit,
            out CheckBox cb, out TextBox tbCnt, out TextBox tbPrice, out Label lblSub,
            Action<bool> setEnabled, Action<string> setCnt, Action<string> setPrice)
        {
            cb = new CheckBox { Text = name, ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, y + 2) };
            CheckBox localCb = cb;
            cb.CheckedChanged += (s, e) => { if (!_syncing) setEnabled(localCb.Checked); };

            tbCnt = new TextBox { Location = new Point(106, y), Width = 78, TextAlign = HorizontalAlignment.Right };
            TextBox localCnt = tbCnt;
            tbCnt.TextChanged += (s, e) => { if (!_syncing) setCnt(localCnt.Text); };

            var l1 = new Label { Text = unit, ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(188, y + 3) };

            tbPrice = new TextBox { Location = new Point(224, y), Width = 78, TextAlign = HorizontalAlignment.Right };
            TextBox localPrice = tbPrice;
            tbPrice.TextChanged += (s, e) => { if (!_syncing) setPrice(localPrice.Text); };

            var l2 = new Label { Text = priceUnit, ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(306, y + 3) };
            lblSub = new Label { ForeColor = LunaTheme.LunaBlueDark, Font = LunaTheme.UiFont(9f, FontStyle.Bold), AutoSize = true, Location = new Point(372, y + 3) };

            parent.Controls.AddRange(new Control[] { cb, tbCnt, l1, tbPrice, l2, lblSub });
        }

        public void SyncFromStore()
        {
            if (IsDisposed) return;
            _syncing = true;
            try
            {
                SyncText(_coinBox, _store.CoinText);
                SyncText(_rateBox, _store.RateText);
                for (int i = 0; i < _units.Length; i++)
                {
                    _unitButtons[i].IsToggled = _units[i] == _store.CoinUnit;
                    _unitButtons[i].Invalidate();
                }
                _rateErr.Visible = _store.IsAdvancedRateInvalid;

                _cbRed.Checked = _store.HasRedSkin;
                _lblRed.Text = FormatSkins(_store.HasRedSkin, _store.SelectedRedSkins);
                _rowSpecGold.Visible = _store.ShowSpecialGoldSkin;
                _cbSpecGold.Checked = _store.HasSpecialGoldSkin;
                _lblSpecGold.Text = FormatSkins(_store.HasSpecialGoldSkin, _store.SelectedSpecialGoldSkins);
                _rowGold.Visible = _store.ShowGoldSkin;
                _cbGold.Checked = _store.HasGoldSkin;
                _lblGold.Text = FormatSkins(_store.HasGoldSkin, _store.SelectedGoldSkins);
                _cbKnife.Checked = _store.HasKnifeSkin;
                _lblKnife.Text = FormatSkins(_store.HasKnifeSkin, _store.SelectedKnifeSkins);

                int[] slotsMap = { 2, 4, 6, 9 };
                int sIdx = Array.IndexOf(slotsMap, _store.SafeSlots);
                _cbSafeSlots.SelectedIndex = sIdx >= 0 ? sIdx : 2;
                _cbTrialCard.Checked = _store.HasNineSlotTrialCard;
                _tbTrialCardCount.Enabled = _store.HasNineSlotTrialCard;
                SyncText(_tbTrialCardCount, _store.NineSlotTrialCardCountText);

                _cbStamina.SelectedIndex = Math.Max(0, Math.Min(6, _store.StaminaLevel - 1));
                _cbWeight.SelectedIndex = Math.Max(0, Math.Min(6, _store.WeightLevel - 1));
                _cbDiving.SelectedIndex = _store.DivingCenterLevel ?? 0;
                _cbDecontam.SelectedIndex = _store.DecontaminationLevel ?? 0;

                SyncSpecial(_cbABig, _tbABigCnt, _tbABigPrice, _lblABigSub, _store.HasABigAmmo, _store.ABigAmmoCountText, _store.ABigAmmoUnitPriceText);
                SyncSpecial(_cbTier6, _tbTier6Cnt, _tbTier6Price, _lblTier6Sub, _store.HasTier6Armor, _store.Tier6ArmorCountText, _store.Tier6ArmorUnitPriceText);
                SyncSpecial(_cbRedAmmo, _tbRedCnt, _tbRedPrice, _lblRedSub, _store.HasRedAmmo, _store.RedAmmoCountText, _store.RedAmmoUnitPriceText);

                CalcState state = _store.AdvancedCalcState;
                if (state.IsValid)
                {
                    _rmbLabel.Text = "¥ " + state.RmbFormatted;
                    _rmbLabel.ForeColor = LunaTheme.LunaBlueDark;
                    _breakdownLabel.Text = state.BreakdownText ?? string.Empty;
                    _remarkPreview.Text = state.Remark;
                    _copyRemarkBtn.Enabled = true;
                    _copyAmountBtn.Enabled = true;
                }
                else if (state.IsError)
                {
                    _rmbLabel.Text = "输入有误";
                    _rmbLabel.ForeColor = LunaTheme.DangerRed;
                    _breakdownLabel.Text = state.ErrorMessage;
                    _remarkPreview.Text = state.ErrorMessage;
                    _copyRemarkBtn.Enabled = false;
                    _copyAmountBtn.Enabled = false;
                }
                else
                {
                    _rmbLabel.Text = "—";
                    _rmbLabel.ForeColor = LunaTheme.TextSecondary;
                    _breakdownLabel.Text = string.Empty;
                    _remarkPreview.Text = "填写哈夫币数量与比例后自动生成交易备注";
                    _copyRemarkBtn.Enabled = false;
                    _copyAmountBtn.Enabled = false;
                }
                _copyRemarkBtn.Invalidate();
                _copyAmountBtn.Invalidate();
            }
            finally { _syncing = false; }
        }

        private static void SyncText(TextBox tb, string val)
        {
            string s = val ?? string.Empty;
            if (tb.Text != s) { tb.Text = s; tb.SelectionStart = s.Length; }
        }

        private static void SyncSpecial(CheckBox cb, TextBox cnt, TextBox price, Label sub, bool on, string cText, string pText)
        {
            cb.Checked = on;
            cnt.Enabled = on;
            price.Enabled = on;
            SyncText(cnt, cText);
            SyncText(price, pText);
            ExactDecimal val = HavocCalculator.CalcSpecialItemSubtotal(on, cText, pText);
            sub.Text = val.IsPositive ? ("+ ¥" + HavocCalculator.CleanString(val)) : string.Empty;
        }

        private static string FormatSkins(bool on, IList<string> list)
        {
            if (!on) return "未开启";
            return (list == null || list.Count == 0) ? "已开启（未指定款式）" : string.Join("、", list);
        }

        public void CopyAmount()
        {
            CalcState state = _store.AdvancedCalcState;
            if (!state.IsValid) return;
            if (Program.CopyToClipboard(state.RmbFormatted))
            {
                _store.RecordHistory(state.RmbFormatted, state.Remark);
                _toast("已复制金额：¥ " + state.RmbFormatted);
            }
        }

        public void CopyRemark()
        {
            CalcState state = _store.AdvancedCalcState;
            if (!state.IsValid) return;
            if (Program.CopyToClipboard(state.Remark))
            {
                _store.RecordHistory(state.RmbFormatted, state.Remark);
                _toast("已复制完整备注");
            }
        }

        public void ResetCurrent()
        {
            _store.ResetAdvanced();
            _toast("已重置进阶折算");
        }
    }
}
