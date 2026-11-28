using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.WinXP.Luna.Controls;

namespace HavRate.WinXP.Luna.Forms
{
    public sealed class SkinSelectForm : Form
    {
        private readonly HavocStore _store;
        private readonly SkinCategory _category;
        private readonly SkinCatalogItem[] _catalog;
        private readonly TextBox _searchBox;
        private readonly Label _summaryLabel;
        private readonly LunaButton _clearBtn;
        private readonly CheckedListBox _listBox;
        private readonly List<string> _visibleNames = new List<string>();
        private bool _rebuilding;

        public SkinSelectForm(HavocStore store, SkinCategory category)
        {
            _store = store;
            _category = category;
            _catalog = SkinCatalog.GetCatalog(category);

            Text = category.GetSelectTitle();
            Size = new Size(430, 500);
            MinimumSize = new Size(360, 380);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = LunaTheme.CanvasBeige;
            Font = LunaTheme.UiFont(9f);

            var topPanel = new Panel { Dock = DockStyle.Top, Height = 68, Padding = new Padding(12, 10, 12, 6), BackColor = LunaTheme.CanvasBeige };
            var searchLabel = new Label { Text = "筛选：", AutoSize = true, Location = new Point(12, 14) };
            _searchBox = new TextBox { Location = new Point(54, 11), Width = 340, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _searchBox.TextChanged += (s, e) => RebuildList();

            _summaryLabel = new Label { Location = new Point(12, 42), AutoSize = true, ForeColor = LunaTheme.TextSecondary };
            _clearBtn = new LunaButton { Text = "清空已选", Width = 80, Height = 24, Location = new Point(314, 38), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _clearBtn.Click += (s, e) => { _store.ClearSkins(_category); RebuildList(); };

            topPanel.Controls.Add(searchLabel);
            topPanel.Controls.Add(_searchBox);
            topPanel.Controls.Add(_summaryLabel);
            topPanel.Controls.Add(_clearBtn);

            var listHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 2, 12, 8), BackColor = LunaTheme.CanvasBeige };
            _listBox = new CheckedListBox
            {
                Dock = DockStyle.Fill,
                CheckOnClick = true,
                BorderStyle = BorderStyle.Fixed3D,
                BackColor = Color.White,
                Font = LunaTheme.UiFont(9.5f)
            };
            _listBox.ItemCheck += ListBox_ItemCheck;
            listHost.Controls.Add(_listBox);

            var footer = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(12, 8, 12, 8), BackColor = LunaTheme.CanvasBeige };
            var okBtn = new LunaButton { Text = "确定", IsPrimary = true, Width = 88, Height = 28, Dock = DockStyle.Right };
            okBtn.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
            footer.Controls.Add(okBtn);
            AcceptButton = okBtn;
            CancelButton = okBtn;

            Controls.Add(listHost);
            Controls.Add(topPanel);
            Controls.Add(footer);

            RebuildList();
        }

        private void RebuildList()
        {
            _rebuilding = true;
            try
            {
                _listBox.BeginUpdate();
                _listBox.Items.Clear();
                _visibleNames.Clear();

                string q = (_searchBox.Text ?? string.Empty).Trim();
                var selected = new HashSet<string>(_store.SelectedSkins(_category), StringComparer.Ordinal);

                _summaryLabel.Text = selected.Count > 0
                    ? string.Format("已选择 {0} / {1} 款", selected.Count, _catalog.Length)
                    : string.Format("共 {0} 款可选（勾选即生效）", _catalog.Length);
                _clearBtn.Visible = selected.Count > 0;

                for (int i = 0; i < _catalog.Length; i++)
                {
                    SkinCatalogItem item = _catalog[i];
                    if (q.Length > 0)
                    {
                        bool hitName = item.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                        bool hitSub = !string.IsNullOrEmpty(item.Subtitle) && item.Subtitle.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                        if (!hitName && !hitSub) continue;
                    }
                    string label = string.IsNullOrEmpty(item.Subtitle) ? item.Name : string.Format("{0}  ({1})", item.Name, item.Subtitle);
                    _visibleNames.Add(item.Name);
                    _listBox.Items.Add(label, selected.Contains(item.Name));
                }
            }
            finally
            {
                _listBox.EndUpdate();
                _rebuilding = false;
            }
        }

        private void ListBox_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (_rebuilding || e.Index < 0 || e.Index >= _visibleNames.Count) return;
            string skinName = _visibleNames[e.Index];
            BeginInvoke(new Action(() =>
            {
                _store.ToggleSkin(skinName, _category);
                var selected = _store.SelectedSkins(_category);
                _summaryLabel.Text = selected.Count > 0
                    ? string.Format("已选择 {0} / {1} 款", selected.Count, _catalog.Length)
                    : string.Format("共 {0} 款可选（勾选即生效）", _catalog.Length);
                _clearBtn.Visible = selected.Count > 0;
            }));
        }
    }
}
