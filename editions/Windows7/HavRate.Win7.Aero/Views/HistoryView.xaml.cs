using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.Win7.Aero.Helpers;

namespace HavRate.Win7.Aero.Views
{
    public partial class HistoryView : UserControl
    {
        public HistoryView()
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
                RebuildList();
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (Store != null) Store.StateChanged -= OnStoreStateChanged;
        }

        private void OnStoreStateChanged(object sender, EventArgs e) { RebuildList(); }

        private void RebuildList()
        {
            if (Store == null) return;

            IList<HistoryEntry> all = Store.HistoryEntries;
            string query = (SearchBox.Text ?? string.Empty).Trim();
            ClearAllButton.IsEnabled = all.Count > 0;
            SubtitleText.Text = string.Format("共 {0} 条记录（上限 {1} 条）· 右键卡片可快捷操作", all.Count, Store.HistoryLimit);

            HistoryListPanel.Children.Clear();
            var filtered = new List<HistoryEntry>();
            for (int i = 0; i < all.Count; i++)
            {
                HistoryEntry item = all[i];
                if (query.Length == 0
                    || item.Remark.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || item.RmbFormatted.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || item.TimestampText.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    filtered.Add(item);
                }
            }

            if (filtered.Count == 0)
            {
                EmptyStatePanel.Visibility = Visibility.Visible;
                EmptyTitleText.Text = all.Count > 0 ? "未找到匹配的历史记录" : "暂无折算记录";
                EmptyDescText.Text = all.Count > 0 ? "尝试调整搜索关键词，或清空搜索框查看全部记录。" : "在纯币折算或进阶折算中复制金额或备注后，将自动保存在这里。";
                return;
            }

            EmptyStatePanel.Visibility = Visibility.Collapsed;
            Style cardStyle = TryFindResource("AeroCardStyle") as Style;
            Style btnStyle = TryFindResource("AeroButtonStyle") as Style;

            for (int i = 0; i < filtered.Count; i++)
            {
                HistoryListPanel.Children.Add(BuildEntryCard(filtered[i], cardStyle, btnStyle));
            }
        }

        private UIElement BuildEntryCard(HistoryEntry entry, Style cardStyle, Style btnStyle)
        {
            var card = new Border { Padding = new Thickness(14, 11, 14, 11), Margin = new Thickness(0, 0, 0, 9) };
            if (cardStyle != null) card.Style = cardStyle;

            var ctx = new ContextMenu();
            var mRemark = new MenuItem { Header = "复制备注" }; mRemark.Click += (s, e) => CopyRemark(entry);
            var mAmount = new MenuItem { Header = "复制金额" }; mAmount.Click += (s, e) => CopyAmount(entry);
            var mDel = new MenuItem { Header = "删除此条" }; mDel.Click += (s, e) => Store.DeleteHistoryEntry(entry.Id);
            ctx.Items.Add(mRemark); ctx.Items.Add(mAmount); ctx.Items.Add(new Separator()); ctx.Items.Add(mDel);
            card.ContextMenu = ctx;

            var stack = new StackPanel();
            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock
            {
                Text = "¥ " + entry.RmbFormatted,
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x33, 0x99)),
                Margin = new Thickness(0, 0, 12, 0)
            });
            left.Children.Add(new TextBlock
            {
                Text = entry.TimestampText,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0x77, 0x88, 0x99)),
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(left, 0);

            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            var bRemark = new Button { Content = "复制备注", Padding = new Thickness(9, 3, 9, 3), MinHeight = 24, Margin = new Thickness(0, 0, 6, 0) };
            if (btnStyle != null) bRemark.Style = btnStyle;
            bRemark.Click += (s, e) => CopyRemark(entry);

            var bAmount = new Button { Content = "复制金额", Padding = new Thickness(9, 3, 9, 3), MinHeight = 24, Margin = new Thickness(0, 0, 6, 0) };
            if (btnStyle != null) bAmount.Style = btnStyle;
            bAmount.Click += (s, e) => CopyAmount(entry);

            var bDel = new Button { Content = "删除", Padding = new Thickness(9, 3, 9, 3), MinHeight = 24 };
            if (btnStyle != null) bDel.Style = btnStyle;
            bDel.Click += (s, e) => Store.DeleteHistoryEntry(entry.Id);

            actions.Children.Add(bRemark); actions.Children.Add(bAmount); actions.Children.Add(bDel);
            Grid.SetColumn(actions, 1);

            top.Children.Add(left); top.Children.Add(actions);
            stack.Children.Add(top);
            stack.Children.Add(new TextBlock
            {
                Text = entry.Remark,
                FontSize = 12.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x44, 0x55, 0x66)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 7, 0, 0)
            });

            card.Child = stack;
            return card;
        }

        private void CopyRemark(HistoryEntry entry)
        {
            if (ClipboardHelper.CopyText(entry.Remark) && App.MainShell != null) App.MainShell.ShowToast("已复制历史备注");
        }

        private void CopyAmount(HistoryEntry entry)
        {
            if (ClipboardHelper.CopyText(entry.RmbFormatted) && App.MainShell != null) App.MainShell.ShowToast("已复制历史金额：¥ " + entry.RmbFormatted);
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { RebuildList(); }

        private void ClearAllButton_Click(object sender, RoutedEventArgs e)
        {
            if (Store == null || Store.HistoryEntries.Count == 0) return;
            if (MessageBox.Show(Window.GetWindow(this), "确定要清空全部折算历史记录吗？此操作无法撤销。", "清空历史记录", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                Store.ClearHistory();
                if (App.MainShell != null) App.MainShell.ShowToast("已清空全部历史记录");
            }
        }
    }
}
