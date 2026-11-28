using System;
using System.Drawing;
using System.Windows.Forms;
using HavRate.Core.Store;
using HavRate.WinXP.Luna.Controls;

namespace HavRate.WinXP.Luna.Panels
{
    public sealed class LabPanel : UserControl
    {
        private readonly HavocStore _store;
        private readonly CheckBox _cbAutoUnit;
        private readonly CheckBox _cbSpecGold;
        private readonly CheckBox _cbGold;
        private bool _syncing;

        public LabPanel(HavocStore store)
        {
            _store = store;
            Dock = DockStyle.Fill;
            BackColor = LunaTheme.CanvasBeige;
            Padding = new Padding(18, 14, 18, 18);
            Font = LunaTheme.UiFont(9f);

            var title = new Label { Text = "实验室", Font = LunaTheme.UiFont(13f, FontStyle.Bold), ForeColor = LunaTheme.LunaBlueDark, AutoSize = true, Location = new Point(18, 14) };
            var sub = new Label { Text = "实验性功能开关独立保存，恢复默认设置时不会被重置。", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(18, 40) };

            var group = new GroupBox
            {
                Text = "实验性增强功能",
                ForeColor = LunaTheme.LunaBlueDark,
                Location = new Point(18, 68),
                Size = new Size(620, 210),
                BackColor = LunaTheme.CanvasBeige
            };

            _cbAutoUnit = new CheckBox { Text = "哈夫币单位自动识别", Font = LunaTheme.UiFont(9.5f, FontStyle.Bold), ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(16, 28) };
            _cbAutoUnit.CheckedChanged += (s, e) => { if (!_syncing) _store.SetAutoDetectCoinUnit(_cbAutoUnit.Checked); };
            var d1 = new Label { Text = "输入 53M、530K、1.2B 等带后缀数字时，自动切换对应单位并提取数值。", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(34, 52) };

            _cbSpecGold = new CheckBox { Text = "显示特殊金皮选项", Font = LunaTheme.UiFont(9.5f, FontStyle.Bold), ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(16, 86) };
            _cbSpecGold.CheckedChanged += (s, e) => { if (!_syncing) _store.SetShowSpecialGoldSkin(_cbSpecGold.Checked); };
            var d2 = new Label { Text = "在进阶折算的皮肤层中显示「特殊金皮」独立多选条目（飞虎、铁面判官、蛟龙突击队等）。", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(34, 110) };

            _cbGold = new CheckBox { Text = "显示常规金皮选项", Font = LunaTheme.UiFont(9.5f, FontStyle.Bold), ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(16, 144) };
            _cbGold.CheckedChanged += (s, e) => { if (!_syncing) _store.SetShowGoldSkin(_cbGold.Checked); };
            var d3 = new Label { Text = "在进阶折算的皮肤层中显示「金皮」多选条目（含各赛季通行证与联动金皮）。", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(34, 168) };

            group.Controls.AddRange(new Control[] { _cbAutoUnit, d1, _cbSpecGold, d2, _cbGold, d3 });
            Controls.AddRange(new Control[] { title, sub, group });

            _store.StateChanged += (s, e) => SyncFromStore();
            SyncFromStore();
        }

        private void SyncFromStore()
        {
            if (IsDisposed) return;
            _syncing = true;
            try
            {
                _cbAutoUnit.Checked = _store.AutoDetectCoinUnit;
                _cbSpecGold.Checked = _store.ShowSpecialGoldSkin;
                _cbGold.Checked = _store.ShowGoldSkin;
            }
            finally { _syncing = false; }
        }
    }
}
