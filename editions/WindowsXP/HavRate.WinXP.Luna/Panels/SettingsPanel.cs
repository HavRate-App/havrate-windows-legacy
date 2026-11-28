using System;
using System.Drawing;
using System.Windows.Forms;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.WinXP.Luna.Controls;

namespace HavRate.WinXP.Luna.Panels
{
    public sealed class SettingsPanel : UserControl
    {
        private readonly HavocStore _store;
        private readonly Action<string> _toast;
        private readonly ComboBox _cbStartPage, _cbDefaultUnit, _cbPrecision, _cbRounding, _cbSeparator, _cbHistoryLimit;
        private readonly TextBox _tbDefaultRate, _tbABig, _tbTier6, _tbRedAmmo;
        private readonly Label _lblRateErr, _lblSampleCalc, _lblSampleRemark;
        private readonly CheckBox _cbIncludePrice, _cbAutoSave, _cbLayerSkins, _cbLayerSafe, _cbLayerBase, _cbLayerSpecial;
        private readonly LunaButton _clearHistBtn;
        private bool _syncing;

        public SettingsPanel(HavocStore store, Action<string> toast)
        {
            _store = store;
            _toast = toast;

            Dock = DockStyle.Fill;
            BackColor = LunaTheme.CanvasBeige;
            AutoScroll = true;
            Padding = new Padding(18, 14, 18, 18);
            Font = LunaTheme.UiFont(9f);

            var title = new Label { Text = "设置", Font = LunaTheme.UiFont(13f, FontStyle.Bold), ForeColor = LunaTheme.LunaBlueDark, AutoSize = true, Location = new Point(18, 14) };

            var flow = new FlowLayoutPanel
            {
                Location = new Point(18, 44),
                Width = 626,
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = LunaTheme.CanvasBeige
            };

            // 1. Startup & Defaults
            var g1 = MakeGroup("启动与默认", 620, 186);
            g1.Controls.Add(new Label { Text = "默认启动页：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 26) });
            _cbStartPage = MakeCombo(116, 22, 130, new[] { "纯币折算", "进阶折算" });
            _cbStartPage.SelectedIndexChanged += (s, e) => { if (!_syncing) _store.SetStartPage(_cbStartPage.SelectedIndex == 1 ? StartPageOption.Advanced : StartPageOption.Pure); };
            g1.Controls.Add(_cbStartPage);

            g1.Controls.Add(new Label { Text = "默认单位：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(284, 26) });
            _cbDefaultUnit = MakeCombo(356, 22, 130, new[] { "无", "K(千)", "M(百万)", "B(十亿)" });
            _cbDefaultUnit.SelectedIndexChanged += (s, e) => { if (!_syncing && _cbDefaultUnit.SelectedIndex >= 0) _store.SetDefaultCoinUnit(EnumExtensions.AllCoinUnits[_cbDefaultUnit.SelectedIndex]); };
            g1.Controls.Add(_cbDefaultUnit);

            g1.Controls.Add(new Label { Text = "默认比例 1 :", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 62) });
            _tbDefaultRate = new TextBox { Location = new Point(116, 58), Width = 100 };
            _tbDefaultRate.TextChanged += (s, e) => { if (!_syncing) _store.SetDefaultRate(_tbDefaultRate.Text); };
            g1.Controls.Add(_tbDefaultRate);
            g1.Controls.Add(new Label { Text = "万（留空不预设）", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(222, 62) });
            _lblRateErr = new Label { Text = "比例必须大于 0", ForeColor = LunaTheme.DangerRed, AutoSize = true, Location = new Point(356, 62), Visible = false };
            g1.Controls.Add(_lblRateErr);

            g1.Controls.Add(new Label { Text = "特殊物品默认单价：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 98) });
            g1.Controls.Add(new Label { Text = "A大子弹", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(14, 124) });
            _tbABig = new TextBox { Location = new Point(72, 120), Width = 68, TextAlign = HorizontalAlignment.Right };
            _tbABig.TextChanged += (s, e) => { if (!_syncing) _store.SetDefaultABigAmmoPrice(_tbABig.Text); };
            g1.Controls.Add(_tbABig);
            g1.Controls.Add(new Label { Text = "元/发", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(144, 124) });

            g1.Controls.Add(new Label { Text = "六套", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(206, 124) });
            _tbTier6 = new TextBox { Location = new Point(242, 120), Width = 68, TextAlign = HorizontalAlignment.Right };
            _tbTier6.TextChanged += (s, e) => { if (!_syncing) _store.SetDefaultTier6ArmorPrice(_tbTier6.Text); };
            g1.Controls.Add(_tbTier6);
            g1.Controls.Add(new Label { Text = "元/套", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(314, 124) });

            g1.Controls.Add(new Label { Text = "红弹", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(376, 124) });
            _tbRedAmmo = new TextBox { Location = new Point(412, 120), Width = 68, TextAlign = HorizontalAlignment.Right };
            _tbRedAmmo.TextChanged += (s, e) => { if (!_syncing) _store.SetDefaultRedAmmoPrice(_tbRedAmmo.Text); };
            g1.Controls.Add(_tbRedAmmo);
            g1.Controls.Add(new Label { Text = "元/组", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(484, 124) });
            flow.Controls.Add(g1);

            // 2. Calculation & Remark
            var g2 = MakeGroup("折算与备注格式", 620, 162);
            g2.Controls.Add(new Label { Text = "小数位数：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 26) });
            _cbPrecision = MakeCombo(88, 22, 108, new[] { "2位小数", "1位小数", "取整" });
            _cbPrecision.SelectedIndexChanged += (s, e) => { if (!_syncing && _cbPrecision.SelectedIndex >= 0) _store.SetAmountPrecision(EnumExtensions.AllAmountPrecisions[_cbPrecision.SelectedIndex]); };
            g2.Controls.Add(_cbPrecision);

            g2.Controls.Add(new Label { Text = "取整方式：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(214, 26) });
            _cbRounding = MakeCombo(288, 22, 110, new[] { "四舍五入", "向下取整", "向上取整" });
            _cbRounding.SelectedIndexChanged += (s, e) => { if (!_syncing && _cbRounding.SelectedIndex >= 0) _store.SetAmountRounding(EnumExtensions.AllAmountRoundings[_cbRounding.SelectedIndex]); };
            g2.Controls.Add(_cbRounding);

            g2.Controls.Add(new Label { Text = "分隔符：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(416, 26) });
            _cbSeparator = MakeCombo(476, 22, 120, new[] { "竖线 |", "斜杠 /", "空格", "换行" });
            _cbSeparator.SelectedIndexChanged += (s, e) => { if (!_syncing && _cbSeparator.SelectedIndex >= 0) _store.SetRemarkSeparator(EnumExtensions.AllRemarkSeparators[_cbSeparator.SelectedIndex]); };
            g2.Controls.Add(_cbSeparator);

            _lblSampleCalc = new Label { ForeColor = LunaTheme.LunaBlueDark, Font = LunaTheme.UiFont(9f, FontStyle.Bold), AutoSize = true, Location = new Point(14, 60) };
            _lblSampleRemark = new Label { ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(14, 84), MaximumSize = new Size(590, 42) };
            _cbIncludePrice = new CheckBox { Text = "备注附带特殊物品单价（如 A大子弹:10发(0.5元/发)）", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 128) };
            _cbIncludePrice.CheckedChanged += (s, e) => { if (!_syncing) _store.SetIncludeSpecialItemPriceInRemark(_cbIncludePrice.Checked); };
            g2.Controls.AddRange(new Control[] { _lblSampleCalc, _lblSampleRemark, _cbIncludePrice });
            flow.Controls.Add(g2);

            // 3. Layers & History
            var g3 = MakeGroup("进阶面板与历史记录", 620, 146);
            g3.Controls.Add(new Label { Text = "进阶默认展开：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 26) });
            _cbLayerSkins = new CheckBox { Text = "红皮 & 刀皮", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(114, 24) };
            _cbLayerSafe = new CheckBox { Text = "保险", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(220, 24) };
            _cbLayerBase = new CheckBox { Text = "特勤处", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(286, 24) };
            _cbLayerSpecial = new CheckBox { Text = "特殊物品", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(366, 24) };
            _cbLayerSkins.CheckedChanged += (s, e) => { if (!_syncing) _store.SetDefaultShowSkinsLayer(_cbLayerSkins.Checked); };
            _cbLayerSafe.CheckedChanged += (s, e) => { if (!_syncing) _store.SetDefaultShowSafeBoxLayer(_cbLayerSafe.Checked); };
            _cbLayerBase.CheckedChanged += (s, e) => { if (!_syncing) _store.SetDefaultShowBaseLayer(_cbLayerBase.Checked); };
            _cbLayerSpecial.CheckedChanged += (s, e) => { if (!_syncing) _store.SetDefaultShowSpecialItemsLayer(_cbLayerSpecial.Checked); };

            _cbAutoSave = new CheckBox { Text = "复制时自动保存历史", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(14, 60) };
            _cbAutoSave.CheckedChanged += (s, e) => { if (!_syncing) _store.SetAutoSaveHistory(_cbAutoSave.Checked); };

            g3.Controls.Add(new Label { Text = "历史保留上限：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(214, 62) });
            _cbHistoryLimit = MakeCombo(312, 58, 100, new[] { "20条", "50条", "100条" });
            _cbHistoryLimit.SelectedIndexChanged += (s, e) => { if (!_syncing && _cbHistoryLimit.SelectedIndex >= 0) _store.SetHistoryLimit(HavocStore.HistoryLimitOptions[_cbHistoryLimit.SelectedIndex]); };

            _clearHistBtn = new LunaButton { Text = "清空历史", Width = 96, Height = 28, Location = new Point(14, 102) };
            _clearHistBtn.Click += (s, e) =>
            {
                if (_store.HistoryEntries.Count == 0) return;
                if (MessageBox.Show(FindForm(), "确定要清空全部折算历史记录吗？", "清空历史", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    _store.ClearHistory();
                    _toast("已清空全部历史记录");
                }
            };
            var resetDefBtn = new LunaButton { Text = "恢复默认设置", Width = 114, Height = 28, Location = new Point(120, 102) };
            resetDefBtn.Click += (s, e) =>
            {
                if (MessageBox.Show(FindForm(), "将「设置」中的所有偏好恢复为默认值（不影响历史记录与实验室开关）？", "恢复默认设置", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    _store.ResetDefaultSettings();
                    _toast("已恢复默认设置");
                }
            };

            g3.Controls.AddRange(new Control[] { _cbLayerSkins, _cbLayerSafe, _cbLayerBase, _cbLayerSpecial, _cbAutoSave, _cbHistoryLimit, _clearHistBtn, resetDefBtn });
            flow.Controls.Add(g3);

            // 4. About with Era Plaque
            var g4 = MakeGroup("关于", 620, 134);
            g4.Controls.Add(new Label { Text = "哈夫币折算器  V1.0", Font = LunaTheme.UiFont(10.5f, FontStyle.Bold), ForeColor = LunaTheme.LunaBlueDark, AutoSize = true, Location = new Point(14, 24) });
            g4.Controls.Add(new Label { Text = "时代规范与技术栈：Windows XP · Luna / WinForms .NET 4.0", Font = LunaTheme.UiFont(9f, FontStyle.Bold), ForeColor = LunaTheme.LunaLinkBlue, AutoSize = true, Location = new Point(14, 52) });
            g4.Controls.Add(new Label { Text = "运行架构：" + (Environment.Is64BitProcess ? "Windows 64-bit" : "Windows 32-bit (x86)"), ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(14, 74) });
            g4.Controls.Add(new Label { Text = "纯本地离线运行，零第三方运行库依赖。天空属于哈夫克！", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(14, 98) });
            flow.Controls.Add(g4);

            Controls.Add(title);
            Controls.Add(flow);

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
                Margin = new Padding(0, 0, 0, 10)
            };
        }

        private static ComboBox MakeCombo(int x, int y, int w, string[] items)
        {
            var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(x, y), Width = w };
            cb.Items.AddRange(items);
            return cb;
        }

        private void SyncFromStore()
        {
            if (IsDisposed) return;
            _syncing = true;
            try
            {
                _cbStartPage.SelectedIndex = _store.StartPage == StartPageOption.Advanced ? 1 : 0;
                _cbDefaultUnit.SelectedIndex = Array.IndexOf(EnumExtensions.AllCoinUnits, _store.DefaultCoinUnit);
                SyncText(_tbDefaultRate, _store.DefaultRateText);
                _lblRateErr.Visible = _store.IsDefaultRateInvalid;

                SyncText(_tbABig, _store.DefaultABigAmmoPriceText);
                SyncText(_tbTier6, _store.DefaultTier6ArmorPriceText);
                SyncText(_tbRedAmmo, _store.DefaultRedAmmoPriceText);

                _cbPrecision.SelectedIndex = Array.IndexOf(EnumExtensions.AllAmountPrecisions, _store.AmountPrecision);
                _cbRounding.SelectedIndex = Array.IndexOf(EnumExtensions.AllAmountRoundings, _store.AmountRounding);
                _cbSeparator.SelectedIndex = Array.IndexOf(EnumExtensions.AllRemarkSeparators, _store.RemarkSeparator);

                CalcState sample = _store.SettingsSampleCalcState;
                if (sample.IsValid)
                {
                    _lblSampleCalc.Text = "示例（53.05M 按 1:53）：¥" + sample.RmbFormatted;
                    _lblSampleRemark.Text = "预览：" + sample.Remark.Replace("\n", " ↵ ");
                }

                _cbIncludePrice.Checked = _store.IncludeSpecialItemPriceInRemark;
                _cbLayerSkins.Checked = _store.DefaultShowSkinsLayer;
                _cbLayerSafe.Checked = _store.DefaultShowSafeBoxLayer;
                _cbLayerBase.Checked = _store.DefaultShowBaseLayer;
                _cbLayerSpecial.Checked = _store.DefaultShowSpecialItemsLayer;
                _cbAutoSave.Checked = _store.AutoSaveHistory;
                _cbHistoryLimit.SelectedIndex = Array.IndexOf(HavocStore.HistoryLimitOptions, _store.HistoryLimit);
                _clearHistBtn.Enabled = _store.HistoryEntries.Count > 0;
                _clearHistBtn.Invalidate();
            }
            finally { _syncing = false; }
        }

        private static void SyncText(TextBox tb, string val)
        {
            string s = val ?? string.Empty;
            if (tb.Text != s) { tb.Text = s; tb.SelectionStart = s.Length; }
        }
    }
}
