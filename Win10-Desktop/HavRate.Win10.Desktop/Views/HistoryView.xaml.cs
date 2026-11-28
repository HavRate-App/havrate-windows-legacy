using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.Win10.Desktop.Helpers;

namespace HavRate.Win10.Desktop.Views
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
            if (Store != null)
            {
                Store.StateChanged -= OnStoreStateChanged;
            }
        }

        private void OnStoreStateChanged(object sender, EventArgs e)
        {
            RebuildList();
        }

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
                if (all.Count > 0)
                {
                    EmptyTitleText.Text = "未找到匹配的历史记录";
                    EmptyDescText.Text = "尝试调整搜索关键词，或清空搜索框查看全部记录。";
                }
                else
                {
                    EmptyTitleText.Text = "暂无折算记录";
                    EmptyDescText.Text = "在纯币折算或进阶折算中复制金额或备注后，将自动保存在这里。";
                }
                return;
            }

            EmptyStatePanel.Visibility = Visibility.Collapsed;

            Style cardStyle = TryFindResource("Win10CardStyle") as Style;
            Style btnStyle = TryFindResource("Win10SubtleButtonStyle") as Style;

            for (int i = 0; i < filtered.Count; i++)
            {
                HistoryEntry entry = filtered[i];
                HistoryListPanel.Children.Add(BuildEntryCard(entry, cardStyle, btnStyle));
            }
        }

        private UIElement BuildEntryCard(HistoryEntry entry, Style cardStyle, Style btnStyle)
        {
            var card = new Border
            {
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };
            if (cardStyle != null) card.Style = cardStyle;

            var ctx = new ContextMenu();
            var mCopyRemark = new MenuItem { Header = "复制备注" };
            mCopyRemark.Click += (s, e) => CopyEntryRemark(entry);
            var mCopyAmount = new MenuItem { Header = "复制金额" };
            mCopyAmount.Click += (s, e) => CopyEntryAmount(entry);
            var mDelete = new MenuItem { Header = "删除此条" };
            mDelete.Click += (s, e) => Store.DeleteHistoryEntry(entry.Id);
            ctx.Items.Add(mCopyRemark);
            ctx.Items.Add(mCopyAmount);
            ctx.Items.Add(new Separator());
            ctx.Items.Add(mDelete);
            card.ContextMenu = ctx;

            var rootStack = new StackPanel();

            var topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftHeader = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var amountText = new TextBlock
            {
                Text = "¥ " + entry.RmbFormatted,
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 12, 0)
            };
            amountText.SetResourceReference(TextBlock.ForegroundProperty, "Win10AccentTextBrush");

            var timeText = new TextBlock
            {
                Text = entry.TimestampText,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            timeText.SetResourceReference(TextBlock.ForegroundProperty, "Win10TextMutedBrush");

            leftHeader.Children.Add(amountText);
            leftHeader.Children.Add(timeText);
            Grid.SetColumn(leftHeader, 0);

            var actionPanel = new StackPanel { Orientation = Orientation.Horizontal };
            var copyRemarkBtn = new Button { Content = "复制备注", Margin = new Thickness(0, 0, 4, 0) };
            if (btnStyle != null) copyRemarkBtn.Style = btnStyle;
            copyRemarkBtn.Click += (s, e) => CopyEntryRemark(entry);

            var copyAmountBtn = new Button { Content = "复制金额", Margin = new Thickness(0, 0, 4, 0) };
            if (btnStyle != null) copyAmountBtn.Style = btnStyle;
            copyAmountBtn.Click += (s, e) => CopyEntryAmount(entry);

            var delBtn = new Button { Content = "删除" };
            if (btnStyle != null) delBtn.Style = btnStyle;
            delBtn.Click += (s, e) => Store.DeleteHistoryEntry(entry.Id);

            actionPanel.Children.Add(copyRemarkBtn);
            actionPanel.Children.Add(copyAmountBtn);
            actionPanel.Children.Add(delBtn);
            Grid.SetColumn(actionPanel, 1);

            topGrid.Children.Add(leftHeader);
            topGrid.Children.Add(actionPanel);
            rootStack.Children.Add(topGrid);

            var remarkText = new TextBlock
            {
                Text = entry.Remark,
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0)
            };
            remarkText.SetResourceReference(TextBlock.ForegroundProperty, "Win10TextSecondaryBrush");
            rootStack.Children.Add(remarkText);

            card.Child = rootStack;
            return card;
        }

        private void CopyEntryRemark(HistoryEntry entry)
        {
            if (ClipboardHelper.CopyText(entry.Remark) && App.MainShell != null)
            {
                App.MainShell.ShowToast("已复制历史备注");
            }
        }

        private void CopyEntryAmount(HistoryEntry entry)
        {
            if (ClipboardHelper.CopyText(entry.RmbFormatted) && App.MainShell != null)
            {
                App.MainShell.ShowToast("已复制历史金额：¥ " + entry.RmbFormatted);
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            RebuildList();
        }

        private void ClearAllButton_Click(object sender, RoutedEventArgs e)
        {
            if (Store == null || Store.HistoryEntries.Count == 0) return;
            MessageBoxResult res = MessageBox.Show(
                Window.GetWindow(this),
                "确定要清空全部折算历史记录吗？此操作无法撤销。",
                "清空历史记录",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                Store.ClearHistory();
                if (App.MainShell != null) App.MainShell.ShowToast("已清空全部历史记录");
            }
        }
    }
}
