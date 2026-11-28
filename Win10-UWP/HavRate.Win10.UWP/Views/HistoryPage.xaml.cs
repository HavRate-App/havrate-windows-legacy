using System;
using System.Collections.Generic;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.Win10.UWP.Helpers;
using Windows.UI;
using Windows.UI.Text;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Documents;
using Windows.UI.Xaml.Media;

namespace HavRate.Win10.UWP.Views
{
    public sealed partial class HistoryPage : Page
    {
        private readonly HavocStore _store = App.Store;
        private readonly ToastService _toast = App.Toast;
        private string _searchQuery = string.Empty;
        private bool _isDialogOpen;

        public HistoryPage()
        {
            InitializeComponent();
            Loaded += Page_Loaded;
            Unloaded += Page_Unloaded;
            ActualThemeChanged += (s, e) => SyncFromStore();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            _store.StateChanged += Store_StateChanged;
            SyncFromStore();
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            _store.StateChanged -= Store_StateChanged;
        }

        private void Store_StateChanged(object sender, EventArgs e)
        {
            SyncFromStore();
        }

        private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            _searchQuery = sender.Text ?? string.Empty;
            SyncFromStore();
        }

        private async void ClearAllButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isDialogOpen || _store.HistoryEntries.Count == 0) return;
            _isDialogOpen = true;
            try
            {
                var dialog = new ContentDialog
                {
                    RequestedTheme = ActualTheme,
                    Title = "清空折算历史",
                    Content = "确定要清空全部 " + _store.HistoryEntries.Count + " 条折算历史吗？此操作不可撤销。",
                    PrimaryButtonText = "清空全部",
                    CloseButtonText = "取消",
                    DefaultButton = ContentDialogButton.Close
                };
                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    _store.ClearHistory();
                    _toast.Show("已清空历史记录", ToastKind.Informational);
                }
            }
            finally
            {
                _isDialogOpen = false;
            }
        }

        private void CopyRemark(HistoryEntry entry)
        {
            ClipboardHelper.CopyText(entry.Remark);
            _toast.Show("已复制备注到剪贴板");
        }

        private void CopyAmount(HistoryEntry entry)
        {
            ClipboardHelper.CopyText(entry.RmbFormatted);
            _toast.Show("已复制金额到剪贴板");
        }

        private void DeleteEntry(HistoryEntry entry)
        {
            _store.DeleteHistoryEntry(entry.Id);
            _toast.Show("已删除该条历史记录", ToastKind.Informational);
        }

        private void SyncFromStore()
        {
            IList<HistoryEntry> allEntries = _store.HistoryEntries;
            int totalCount = allEntries.Count;

            CountBadge.Visibility = totalCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            CountBadgeText.Text = totalCount + " 条";
            ClearAllButton.Visibility = totalCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchBox.IsEnabled = totalCount > 0;

            string query = _searchQuery.Trim();
            var filtered = new List<HistoryEntry>();
            for (int i = 0; i < allEntries.Count; i++)
            {
                HistoryEntry e = allEntries[i];
                if (query.Length == 0
                    || e.Remark.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || e.RmbFormatted.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || e.TimestampText.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    filtered.Add(e);
                }
            }

            HistoryListPanel.Children.Clear();

            if (totalCount == 0)
            {
                HistoryScrollViewer.Visibility = Visibility.Collapsed;
                EmptyStatePanel.Visibility = Visibility.Visible;
                EmptyStateIcon.Glyph = "\uE81C";
                EmptyStateTitle.Text = "暂无折算历史";
                EmptyStateDescription.Text = _store.AutoSaveHistory
                    ? "在「纯币折算」或「进阶折算」点击复制后会自动保存。"
                    : "当前已关闭自动保存历史，可在「设置」中重新开启。";
                return;
            }

            if (filtered.Count == 0)
            {
                HistoryScrollViewer.Visibility = Visibility.Collapsed;
                EmptyStatePanel.Visibility = Visibility.Visible;
                EmptyStateIcon.Glyph = "\uE721";
                EmptyStateTitle.Text = "未找到匹配记录";
                EmptyStateDescription.Text = "没有包含“" + query + "”的折算历史。";
                return;
            }

            HistoryScrollViewer.Visibility = Visibility.Visible;
            EmptyStatePanel.Visibility = Visibility.Collapsed;

            Brush cardFill = ThemeHelper.GetThemeBrush(this, "Win10CardFillBrush");
            Brush cardStroke = ThemeHelper.GetThemeBrush(this, "Win10CardBorderBrush");
            Brush primaryBrush = ThemeHelper.GetThemeBrush(this, "SystemControlForegroundBaseHighBrush");
            Brush secondaryBrush = ThemeHelper.GetThemeBrush(this, "SystemControlForegroundBaseMediumBrush");
            Brush accentBrush = ThemeHelper.GetThemeBrush(this, "SystemControlForegroundAccentBrush");
            Brush dangerBrush = ThemeHelper.GetThemeBrush(this, "Win10DangerBrush");

            for (int i = 0; i < filtered.Count; i++)
            {
                HistoryEntry captured = filtered[i];

                var cardGrid = new Grid { ColumnSpacing = 12 };
                cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var bodyStack = new StackPanel { Spacing = 6 };
                var topRow = new Grid { ColumnSpacing = 10 };
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var amountBlock = new TextBlock
                {
                    Text = "¥" + captured.RmbFormatted,
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Foreground = accentBrush
                };
                Typography.SetNumeralAlignment(amountBlock, FontNumeralAlignment.Tabular);
                topRow.Children.Add(amountBlock);

                var timeBlock = new TextBlock
                {
                    Text = captured.TimestampText,
                    FontSize = 12,
                    Foreground = secondaryBrush,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Typography.SetNumeralAlignment(timeBlock, FontNumeralAlignment.Tabular);
                Grid.SetColumn(timeBlock, 1);
                topRow.Children.Add(timeBlock);

                bodyStack.Children.Add(topRow);
                bodyStack.Children.Add(new TextBlock
                {
                    Text = captured.Remark,
                    FontSize = 13,
                    Foreground = primaryBrush,
                    TextWrapping = TextWrapping.Wrap,
                    MaxLines = 3,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                var mainButton = new Button
                {
                    Content = bodyStack,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Background = new SolidColorBrush(Colors.Transparent),
                    BorderThickness = new Thickness(0),
                    CornerRadius = new CornerRadius(0),
                    Padding = new Thickness(4, 2, 4, 2)
                };
                mainButton.Click += (s, e) => CopyRemark(captured);
                Grid.SetColumn(mainButton, 0);
                cardGrid.Children.Add(mainButton);

                var actionsPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
                var copyBtn = new Button
                {
                    Content = new FontIcon { FontFamily = new FontFamily("Segoe MDL2 Assets"), Glyph = "\uE8C8", FontSize = 14 },
                    Padding = new Thickness(8),
                    Background = new SolidColorBrush(Colors.Transparent),
                    BorderThickness = new Thickness(0),
                    CornerRadius = new CornerRadius(0)
                };
                ToolTipService.SetToolTip(copyBtn, "复制备注");
                AutomationProperties.SetName(copyBtn, "复制备注");
                copyBtn.Click += (s, e) => CopyRemark(captured);
                actionsPanel.Children.Add(copyBtn);

                var delBtn = new Button
                {
                    Content = new FontIcon { FontFamily = new FontFamily("Segoe MDL2 Assets"), Glyph = "\uE74D", FontSize = 14, Foreground = dangerBrush },
                    Padding = new Thickness(8),
                    Background = new SolidColorBrush(Colors.Transparent),
                    BorderThickness = new Thickness(0),
                    CornerRadius = new CornerRadius(0)
                };
                ToolTipService.SetToolTip(delBtn, "删除此条");
                AutomationProperties.SetName(delBtn, "删除此条");
                delBtn.Click += (s, e) => DeleteEntry(captured);
                actionsPanel.Children.Add(delBtn);

                Grid.SetColumn(actionsPanel, 1);
                cardGrid.Children.Add(actionsPanel);

                var menu = new MenuFlyout();
                var mCopyRemark = new MenuFlyoutItem { Text = "复制备注", Icon = new FontIcon { FontFamily = new FontFamily("Segoe MDL2 Assets"), Glyph = "\uE8C8" } };
                mCopyRemark.Click += (s, e) => CopyRemark(captured);
                var mCopyAmount = new MenuFlyoutItem { Text = "仅复制金额", Icon = new FontIcon { FontFamily = new FontFamily("Segoe MDL2 Assets"), Glyph = "\uE8EF" } };
                mCopyAmount.Click += (s, e) => CopyAmount(captured);
                var mDelete = new MenuFlyoutItem { Text = "删除", Icon = new FontIcon { FontFamily = new FontFamily("Segoe MDL2 Assets"), Glyph = "\uE74D" } };
                mDelete.Click += (s, e) => DeleteEntry(captured);
                menu.Items.Add(mCopyRemark);
                menu.Items.Add(mCopyAmount);
                menu.Items.Add(new MenuFlyoutSeparator());
                menu.Items.Add(mDelete);

                HistoryListPanel.Children.Add(new Border
                {
                    Background = cardFill,
                    BorderBrush = cardStroke,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(0),
                    Padding = new Thickness(12, 10, 10, 10),
                    Child = cardGrid,
                    ContextFlyout = menu
                });
            }
        }
    }
}
