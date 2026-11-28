using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.WinXP.Luna.Controls;

namespace HavRate.WinXP.Luna.Panels
{
    public sealed class HistoryPanel : UserControl
    {
        private readonly HavocStore _store;
        private readonly Action<string> _toast;
        private readonly Label _subtitle;
        private readonly TextBox _searchBox;
        private readonly LunaButton _clearBtn;
        private readonly ListView _listView;
        private readonly List<HistoryEntry> _filtered = new List<HistoryEntry>();

        public HistoryPanel(HavocStore store, Action<string> toast)
        {
            _store = store;
            _toast = toast;

            Dock = DockStyle.Fill;
            BackColor = LunaTheme.CanvasBeige;
            Padding = new Padding(18, 14, 18, 14);
            Font = LunaTheme.UiFont(9f);

            var top = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = LunaTheme.CanvasBeige };
            var title = new Label { Text = "折算历史", Font = LunaTheme.UiFont(13f, FontStyle.Bold), ForeColor = LunaTheme.LunaBlueDark, AutoSize = true, Location = new Point(0, 0) };
            _subtitle = new Label { Text = "双击可复制备注，右键查看更多操作", ForeColor = LunaTheme.TextSecondary, AutoSize = true, Location = new Point(0, 26) };

            _clearBtn = new LunaButton { Text = "清空全部", Width = 86, Height = 26, Location = new Point(540, 2), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _clearBtn.Click += ClearBtn_Click;

            var lblFind = new Label { Text = "搜索：", AutoSize = true, Location = new Point(0, 54) };
            _searchBox = new TextBox { Location = new Point(46, 51), Width = 420, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _searchBox.TextChanged += (s, e) => Rebuild();

            top.Controls.AddRange(new Control[] { title, _subtitle, _clearBtn, lblFind, _searchBox });

            // Classic XP Details ListView!
            _listView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false,
                BackColor = Color.White,
                BorderStyle = BorderStyle.Fixed3D
            };
            _listView.Columns.Add("时间", 104);
            _listView.Columns.Add("金额 (¥)", 96);
            _listView.Columns.Add("交易备注", 420);
            _listView.DoubleClick += (s, e) => CopySelectedRemark();

            var ctx = new ContextMenuStrip();
            ctx.Items.Add("复制备注", null, (s, e) => CopySelectedRemark());
            ctx.Items.Add("复制金额", null, (s, e) => CopySelectedAmount());
            ctx.Items.Add(new ToolStripSeparator());
            ctx.Items.Add("删除此条", null, (s, e) => DeleteSelected());
            _listView.ContextMenuStrip = ctx;

            var actionBar = new Panel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(0, 8, 0, 0), BackColor = LunaTheme.CanvasBeige };
            var btnCopyR = new LunaButton { Text = "复制选中备注", IsPrimary = true, Width = 114, Height = 28, Location = new Point(0, 8) };
            btnCopyR.Click += (s, e) => CopySelectedRemark();
            var btnCopyA = new LunaButton { Text = "复制选中金额", Width = 114, Height = 28, Location = new Point(122, 8) };
            btnCopyA.Click += (s, e) => CopySelectedAmount();
            var btnDel = new LunaButton { Text = "删除选中", Width = 86, Height = 28, Location = new Point(244, 8) };
            btnDel.Click += (s, e) => DeleteSelected();
            actionBar.Controls.AddRange(new Control[] { btnCopyR, btnCopyA, btnDel });

            Controls.Add(_listView);
            Controls.Add(top);
            Controls.Add(actionBar);

            _store.StateChanged += (s, e) => Rebuild();
            Rebuild();
        }

        private HistoryEntry GetSelected()
        {
            if (_listView.SelectedIndices.Count == 0) return null;
            int idx = _listView.SelectedIndices[0];
            return (idx >= 0 && idx < _filtered.Count) ? _filtered[idx] : null;
        }

        private void CopySelectedRemark()
        {
            HistoryEntry entry = GetSelected();
            if (entry != null && Program.CopyToClipboard(entry.Remark)) _toast("已复制历史备注");
        }

        private void CopySelectedAmount()
        {
            HistoryEntry entry = GetSelected();
            if (entry != null && Program.CopyToClipboard(entry.RmbFormatted)) _toast("已复制历史金额：¥ " + entry.RmbFormatted);
        }

        private void DeleteSelected()
        {
            HistoryEntry entry = GetSelected();
            if (entry != null) _store.DeleteHistoryEntry(entry.Id);
        }

        private void ClearBtn_Click(object sender, EventArgs e)
        {
            if (_store.HistoryEntries.Count == 0) return;
            if (MessageBox.Show(FindForm(), "确定要清空全部折算历史记录吗？此操作无法撤销。", "清空历史记录", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _store.ClearHistory();
                _toast("已清空全部历史记录");
            }
        }

        private void Rebuild()
        {
            if (IsDisposed) return;
            string q = (_searchBox.Text ?? string.Empty).Trim();
            IList<HistoryEntry> all = _store.HistoryEntries;
            _subtitle.Text = string.Format("共 {0} 条记录（上限 {1} 条）· 双击可复制备注，右键查看更多操作", all.Count, _store.HistoryLimit);
            _clearBtn.Enabled = all.Count > 0;
            _clearBtn.Invalidate();

            _filtered.Clear();
            _listView.BeginUpdate();
            _listView.Items.Clear();
            for (int i = 0; i < all.Count; i++)
            {
                HistoryEntry item = all[i];
                if (q.Length == 0
                    || item.Remark.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                    || item.RmbFormatted.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                    || item.TimestampText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _filtered.Add(item);
                    var lvi = new ListViewItem(item.TimestampText);
                    lvi.SubItems.Add("¥ " + item.RmbFormatted);
                    lvi.SubItems.Add(item.Remark.Replace("\n", " · "));
                    _listView.Items.Add(lvi);
                }
            }
            _listView.EndUpdate();
        }
    }
}
