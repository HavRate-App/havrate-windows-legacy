using System;
using System.Drawing;
using System.Windows.Forms;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.WinXP.Luna.Controls;

namespace HavRate.WinXP.Luna.Panels
{
    public sealed class PureConvertPanel : UserControl
    {
        private readonly HavocStore _store;
        private readonly Action<string> _toast;
        private readonly TextBox _coinBox;
        private readonly TextBox _rateBox;
        private readonly Label _unitHintLabel;
        private readonly Label _rateErrorLabel;
        private readonly LunaButton[] _unitButtons;
        private readonly CoinUnit[] _units = EnumExtensions.AllCoinUnits;
        private readonly Label _rmbLabel;
        private readonly Label _statusLabel;
        private readonly TextBox _remarkBox;
        private readonly LunaButton _copyAmountBtn;
        private readonly LunaButton _copyRemarkBtn;
        private bool _syncing;

        public PureConvertPanel(HavocStore store, Action<string> toast)
        {
            _store = store;
            _toast = toast;

            Dock = DockStyle.Fill;
            BackColor = LunaTheme.CanvasBeige;
            AutoScroll = true;
            Padding = new Padding(18, 14, 18, 18);
            Font = LunaTheme.UiFont(9f);

            var title = new Label
            {
                Text = "纯币折算",
                Font = LunaTheme.UiFont(13f, FontStyle.Bold),
                ForeColor = LunaTheme.LunaBlueDark,
                AutoSize = true,
                Location = new Point(18, 14)
            };
            var sub = new Label
            {
                Text = "现金不够使？在这算算吧！",
                ForeColor = LunaTheme.TextSecondary,
                AutoSize = true,
                Location = new Point(18, 40)
            };
            var resetBtn = new LunaButton
            {
                Text = "重置输入",
                Width = 88,
                Location = new Point(562, 18)
            };
            resetBtn.Click += (s, e) => ResetCurrent();

            // Input GroupBox
            var inputGroup = new GroupBox
            {
                Text = "折算参数",
                ForeColor = LunaTheme.LunaBlueDark,
                Location = new Point(18, 68),
                Size = new Size(632, 182),
                BackColor = LunaTheme.CanvasBeige
            };

            var lblCoin = new Label { Text = "哈夫币数量：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(16, 28) };
            _coinBox = new TextBox { Location = new Point(104, 24), Width = 280, Font = LunaTheme.UiFont(10.5f) };
            _coinBox.TextChanged += (s, e) => { if (!_syncing) _store.UpdatePureCoinInput(_coinBox.Text); };

            var lblUnit = new Label { Text = "数量单位：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(16, 64) };
            _unitButtons = new LunaButton[_units.Length];
            int ux = 104;
            for (int i = 0; i < _units.Length; i++)
            {
                CoinUnit captured = _units[i];
                var btn = new LunaButton
                {
                    Text = captured.GetButtonLabel(),
                    Width = i == 0 ? 54 : 78,
                    Height = 26,
                    Location = new Point(ux, 58)
                };
                btn.Click += (s, e) => { if (!_syncing) _store.SelectPureCoinUnit(captured); };
                _unitButtons[i] = btn;
                inputGroup.Controls.Add(btn);
                ux += btn.Width + 8;
            }

            _unitHintLabel = new Label
            {
                Text = "已开启单位自动识别：可直接输入 53M、530K、1.2B",
                ForeColor = LunaTheme.LunaLinkBlue,
                AutoSize = true,
                Location = new Point(104, 90),
                Visible = false
            };

            var lblRate = new Label { Text = "折算比例：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(16, 120) };
            var lblOne = new Label { Text = "1 :", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(104, 120) };
            _rateBox = new TextBox { Location = new Point(128, 116), Width = 140, Font = LunaTheme.UiFont(10.5f) };
            _rateBox.TextChanged += (s, e) => { if (!_syncing) _store.UpdatePureRate(_rateBox.Text); };
            var lblWan = new Label { Text = "万", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(274, 120) };

            _rateErrorLabel = new Label
            {
                Text = "比例必须大于 0",
                ForeColor = LunaTheme.DangerRed,
                AutoSize = true,
                Location = new Point(104, 148),
                Visible = false
            };

            inputGroup.Controls.AddRange(new Control[] { lblCoin, _coinBox, lblUnit, _unitHintLabel, lblRate, lblOne, _rateBox, lblWan, _rateErrorLabel });

            // Result GroupBox
            var resultGroup = new GroupBox
            {
                Text = "折算结果",
                ForeColor = LunaTheme.LunaBlueDark,
                Location = new Point(18, 262),
                Size = new Size(632, 224),
                BackColor = LunaTheme.CanvasBeige
            };

            _rmbLabel = new Label
            {
                Text = "—",
                Font = LunaTheme.UiFont(24f, FontStyle.Bold),
                ForeColor = LunaTheme.LunaBlueDark,
                AutoSize = true,
                Location = new Point(18, 26)
            };

            _statusLabel = new Label
            {
                Text = "请输入哈夫币数量与比例",
                ForeColor = LunaTheme.TextSecondary,
                AutoSize = true,
                Location = new Point(20, 74)
            };

            var lblRemark = new Label { Text = "结构化备注：", ForeColor = LunaTheme.TextPrimary, AutoSize = true, Location = new Point(18, 102) };
            _remarkBox = new TextBox
            {
                Location = new Point(18, 122),
                Size = new Size(594, 46),
                Multiline = true,
                ReadOnly = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.Fixed3D
            };

            _copyAmountBtn = new LunaButton { Text = "复制金额 (Ctrl+Shift+C)", IsPrimary = true, Width = 176, Height = 30, Location = new Point(18, 180) };
            _copyAmountBtn.Click += (s, e) => CopyPrimary();

            _copyRemarkBtn = new LunaButton { Text = "复制备注 (Ctrl+Alt+C)", Width = 176, Height = 30, Location = new Point(204, 180) };
            _copyRemarkBtn.Click += (s, e) => CopyRemark();

            resultGroup.Controls.AddRange(new Control[] { _rmbLabel, _statusLabel, lblRemark, _remarkBox, _copyAmountBtn, _copyRemarkBtn });

            Controls.AddRange(new Control[] { title, sub, resetBtn, inputGroup, resultGroup });

            _store.StateChanged += (s, e) => SyncFromStore();
            SyncFromStore();
        }

        public void SyncFromStore()
        {
            if (IsDisposed) return;
            _syncing = true;
            try
            {
                if (_coinBox.Text != _store.PureCoinText)
                {
                    _coinBox.Text = _store.PureCoinText;
                    _coinBox.SelectionStart = _coinBox.Text.Length;
                }
                if (_rateBox.Text != _store.PureRateText)
                {
                    _rateBox.Text = _store.PureRateText;
                    _rateBox.SelectionStart = _rateBox.Text.Length;
                }

                for (int i = 0; i < _units.Length; i++)
                {
                    _unitButtons[i].IsToggled = _units[i] == _store.PureCoinUnit;
                    _unitButtons[i].Invalidate();
                }

                _unitHintLabel.Visible = _store.AutoDetectCoinUnit;
                _rateErrorLabel.Visible = _store.IsPureRateInvalid;

                CalcState state = _store.PureCalcState;
                if (state.IsValid)
                {
                    _rmbLabel.Text = "¥ " + state.RmbFormatted;
                    _rmbLabel.ForeColor = LunaTheme.LunaBlueDark;
                    _statusLabel.Text = "计算完成，可一键复制金额或交易备注";
                    _statusLabel.ForeColor = LunaTheme.SuccessGreen;
                    _remarkBox.Text = state.Remark;
                    _copyAmountBtn.Enabled = true;
                    _copyRemarkBtn.Enabled = true;
                }
                else if (state.IsError)
                {
                    _rmbLabel.Text = "输入有误";
                    _rmbLabel.ForeColor = LunaTheme.DangerRed;
                    _statusLabel.Text = state.ErrorMessage;
                    _statusLabel.ForeColor = LunaTheme.DangerRed;
                    _remarkBox.Text = string.Empty;
                    _copyAmountBtn.Enabled = false;
                    _copyRemarkBtn.Enabled = false;
                }
                else
                {
                    _rmbLabel.Text = "—";
                    _rmbLabel.ForeColor = LunaTheme.TextSecondary;
                    _statusLabel.Text = "请输入哈夫币数量与比例";
                    _statusLabel.ForeColor = LunaTheme.TextSecondary;
                    _remarkBox.Text = string.Empty;
                    _copyAmountBtn.Enabled = false;
                    _copyRemarkBtn.Enabled = false;
                }
                _copyAmountBtn.Invalidate();
                _copyRemarkBtn.Invalidate();
            }
            finally { _syncing = false; }
        }

        public void CopyPrimary()
        {
            CalcState state = _store.PureCalcState;
            if (!state.IsValid) return;
            if (Program.CopyToClipboard(state.RmbFormatted))
            {
                _store.RecordHistory(state.RmbFormatted, state.Remark);
                _toast("已复制金额：¥ " + state.RmbFormatted);
            }
        }

        public void CopyRemark()
        {
            CalcState state = _store.PureCalcState;
            if (!state.IsValid) return;
            if (Program.CopyToClipboard(state.Remark))
            {
                _store.RecordHistory(state.RmbFormatted, state.Remark);
                _toast("已复制备注");
            }
        }

        public void ResetCurrent()
        {
            _store.ResetPure();
            _toast("已重置纯币折算");
        }
    }
}
