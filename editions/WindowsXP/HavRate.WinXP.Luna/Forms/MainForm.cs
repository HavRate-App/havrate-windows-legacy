using System;
using System.Drawing;
using System.Windows.Forms;
using HavRate.Core.Enums;
using HavRate.Core.Store;
using HavRate.WinXP.Luna.Controls;
using HavRate.WinXP.Luna.Panels;

namespace HavRate.WinXP.Luna.Forms
{
    public sealed class MainForm : Form
    {
        private const string DefaultStatus = "纯本地离线运行 · Ctrl+1~5 切页 · Ctrl+Shift+C 复制金额 · Ctrl+Alt+C 复制备注 · Ctrl+Shift+T 置顶";

        private readonly HavocStore _store = Program.Store;
        private readonly Panel _contentHost;
        private readonly PureConvertPanel _purePanel;
        private readonly AdvancedConvertPanel _advancedPanel;
        private readonly HistoryPanel _historyPanel;
        private readonly LabPanel _labPanel;
        private readonly SettingsPanel _settingsPanel;

        private readonly LunaTaskLink _linkPure, _linkAdvanced, _linkHistory, _linkLab, _linkSettings;
        private readonly LunaTaskLink _linkPinTop, _linkReset;
        private readonly ToolStripStatusLabel _statusLabel;
        private readonly System.Windows.Forms.Timer _statusTimer;

        public MainForm()
        {
            Text = "哈夫币折算器";
            Size = new Size(896, 650);
            MinimumSize = new Size(760, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = LunaTheme.CanvasBeige;
            Font = LunaTheme.UiFont(9f);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                // Keep default icon if extraction fails.
            }

            // Bottom Classic XP StatusStrip
            var statusStrip = new StatusStrip
            {
                BackColor = LunaTheme.CanvasBeige,
                SizingGrip = true
            };
            _statusLabel = new ToolStripStatusLabel
            {
                Text = DefaultStatus,
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var eraStatus = new ToolStripStatusLabel
            {
                Text = "Windows XP · Luna",
                BorderSides = ToolStripStatusLabelBorderSides.Left,
                ForeColor = LunaTheme.TextSecondary
            };
            statusStrip.Items.Add(_statusLabel);
            statusStrip.Items.Add(eraStatus);

            _statusTimer = new System.Windows.Forms.Timer { Interval = 2600 };
            _statusTimer.Tick += (s, e) =>
            {
                _statusTimer.Stop();
                _statusLabel.Text = DefaultStatus;
                _statusLabel.ForeColor = SystemColors.ControlText;
            };

            // Top Luna Royal Blue Header
            var header = new LunaHeaderBanner();

            // Left XP Explorer Blue Task Pane
            var taskPane = new LunaTaskPane();
            var taskFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            var navCard = new LunaTaskCard("功能导航") { Height = 166 };
            _linkPure = new LunaTaskLink("▸ 纯币折算");
            _linkAdvanced = new LunaTaskLink("▸ 进阶折算");
            _linkHistory = new LunaTaskLink("▸ 折算历史");
            _linkLab = new LunaTaskLink("▸ 实验室");
            _linkSettings = new LunaTaskLink("▸ 设置");

            _linkPure.Click += (s, e) => NavigateTo(AppDestination.Pure);
            _linkAdvanced.Click += (s, e) => NavigateTo(AppDestination.Advanced);
            _linkHistory.Click += (s, e) => NavigateTo(AppDestination.History);
            _linkLab.Click += (s, e) => NavigateTo(AppDestination.Lab);
            _linkSettings.Click += (s, e) => NavigateTo(AppDestination.Settings);

            navCard.Body.Controls.AddRange(new Control[] { _linkPure, _linkAdvanced, _linkHistory, _linkLab, _linkSettings });

            var utilCard = new LunaTaskCard("窗口与快捷操作") { Height = 102 };
            _linkPinTop = new LunaTaskLink("○ 窗口置顶");
            _linkPinTop.Click += (s, e) => TogglePinTop();
            _linkReset = new LunaTaskLink("↺ 重置当前折算");
            _linkReset.Click += (s, e) => ResetCurrentPage();
            utilCard.Body.Controls.AddRange(new Control[] { _linkPinTop, _linkReset });

            var infoCard = new LunaTaskCard("详细信息") { Height = 112 };
            var infoText = new Label
            {
                Text = "哈夫币折算器 V1.0\n纯本地离线计算\nWindows XP Luna 版\n天空属于哈夫克！",
                AutoSize = true,
                ForeColor = Color.FromArgb(0x28, 0x3D, 0x6B),
                Font = LunaTheme.UiFont(8.5f),
                BackColor = Color.Transparent
            };
            infoCard.Body.Controls.Add(infoText);

            taskFlow.Controls.Add(navCard);
            taskFlow.Controls.Add(utilCard);
            taskFlow.Controls.Add(infoCard);
            taskPane.Controls.Add(taskFlow);

            // Right Content Host
            _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = LunaTheme.CanvasBeige };

            _purePanel = new PureConvertPanel(_store, ShowToast);
            _advancedPanel = new AdvancedConvertPanel(_store, ShowToast);
            _historyPanel = new HistoryPanel(_store, ShowToast);
            _labPanel = new LabPanel(_store);
            _settingsPanel = new SettingsPanel(_store, ShowToast);

            // WinForms Dock order: Fill first, then Left, Top, Bottom
            Controls.Add(_contentHost);
            Controls.Add(taskPane);
            Controls.Add(header);
            Controls.Add(statusStrip);

            _store.StateChanged += (s, e) => UpdateTaskCounters();
            UpdateTaskCounters();
            NavigateTo(_store.CurrentDestination);
        }

        private void NavigateTo(AppDestination dest)
        {
            _store.CurrentDestination = dest;
            _contentHost.Controls.Clear();

            switch (dest)
            {
                case AppDestination.Pure: _contentHost.Controls.Add(_purePanel); break;
                case AppDestination.Advanced: _contentHost.Controls.Add(_advancedPanel); break;
                case AppDestination.History: _contentHost.Controls.Add(_historyPanel); break;
                case AppDestination.Lab: _contentHost.Controls.Add(_labPanel); break;
                case AppDestination.Settings: _contentHost.Controls.Add(_settingsPanel); break;
            }

            _linkPure.IsActive = dest == AppDestination.Pure;
            _linkAdvanced.IsActive = dest == AppDestination.Advanced;
            _linkHistory.IsActive = dest == AppDestination.History;
            _linkLab.IsActive = dest == AppDestination.Lab;
            _linkSettings.IsActive = dest == AppDestination.Settings;
        }

        private void UpdateTaskCounters()
        {
            int h = _store.HistoryEntries.Count;
            _linkHistory.Text = h > 0 ? string.Format("▸ 折算历史 ({0})", h) : "▸ 折算历史";

            int l = _store.ActiveLabFeatureCount;
            _linkLab.Text = l > 0 ? string.Format("▸ 实验室 ({0})", l) : "▸ 实验室";
        }

        private void TogglePinTop()
        {
            TopMost = !TopMost;
            _linkPinTop.Text = TopMost ? "● 取消置顶" : "○ 窗口置顶";
            _linkPinTop.IsActive = TopMost;
            ShowToast(TopMost ? "窗口已置顶" : "已取消窗口置顶");
        }

        private void ResetCurrentPage()
        {
            if (_store.CurrentDestination == AppDestination.Pure) _purePanel.ResetCurrent();
            else if (_store.CurrentDestination == AppDestination.Advanced) _advancedPanel.ResetCurrent();
        }

        public void ShowToast(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            _statusLabel.Text = "✓ " + msg;
            _statusLabel.ForeColor = LunaTheme.SuccessGreen;
            _statusTimer.Stop();
            _statusTimer.Start();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.D1: NavigateTo(AppDestination.Pure); return true;
                case Keys.Control | Keys.D2: NavigateTo(AppDestination.Advanced); return true;
                case Keys.Control | Keys.D3: NavigateTo(AppDestination.History); return true;
                case Keys.Control | Keys.D4: NavigateTo(AppDestination.Lab); return true;
                case Keys.Control | Keys.D5: NavigateTo(AppDestination.Settings); return true;
                case Keys.Control | Keys.Shift | Keys.C:
                    if (_store.CurrentDestination == AppDestination.Pure) _purePanel.CopyPrimary();
                    else if (_store.CurrentDestination == AppDestination.Advanced) _advancedPanel.CopyAmount();
                    return true;
                case Keys.Control | Keys.Alt | Keys.C:
                    if (_store.CurrentDestination == AppDestination.Pure) _purePanel.CopyRemark();
                    else if (_store.CurrentDestination == AppDestination.Advanced) _advancedPanel.CopyRemark();
                    return true;
                case Keys.Control | Keys.Shift | Keys.R:
                    ResetCurrentPage();
                    return true;
                case Keys.Control | Keys.Shift | Keys.T:
                    TogglePinTop();
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
