using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;

namespace HavRate.Win10.Desktop.Views
{
    public partial class SkinSelectWindow : Window
    {
        private readonly HavocStore _store;
        private readonly SkinCategory _category;
        private readonly SkinCatalogItem[] _catalog;
        private bool _rebuilding;

        public SkinSelectWindow(HavocStore store, SkinCategory category)
        {
            InitializeComponent();
            _store = store;
            _category = category;
            _catalog = SkinCatalog.GetCatalog(category);

            DialogTitleText.Text = category.GetSelectTitle();
            Title = category.GetSelectTitle();

            PreviewKeyDown += OnPreviewKeyDown;
            RebuildList();
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = true;
                Close();
            }
        }

        private void RebuildList()
        {
            _rebuilding = true;
            try
            {
                SkinListPanel.Children.Clear();
                string query = (SearchBox.Text ?? string.Empty).Trim();
                IList<string> selectedList = _store.SelectedSkins(_category);
                var selectedSet = new HashSet<string>(selectedList, StringComparer.Ordinal);

                SummaryText.Text = selectedSet.Count > 0
                    ? string.Format("已选择 {0} / {1} 款", selectedSet.Count, _catalog.Length)
                    : string.Format("共 {0} 款可选（可多选）", _catalog.Length);
                ClearButton.Visibility = selectedSet.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

                Style cbStyle = TryFindResource("Win10CheckBoxStyle") as Style;
                int shown = 0;

                for (int i = 0; i < _catalog.Length; i++)
                {
                    SkinCatalogItem item = _catalog[i];
                    if (query.Length > 0)
                    {
                        bool hitName = item.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                        bool hitSub = !string.IsNullOrEmpty(item.Subtitle)
                            && item.Subtitle.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                        if (!hitName && !hitSub) continue;
                    }

                    shown++;
                    var contentStack = new StackPanel();
                    contentStack.Children.Add(new TextBlock
                    {
                        Text = item.Name,
                        FontSize = 13,
                        FontWeight = FontWeights.Medium
                    });
                    if (!string.IsNullOrEmpty(item.Subtitle))
                    {
                        var subBlock = new TextBlock
                        {
                            Text = item.Subtitle,
                            FontSize = 11.5,
                            Margin = new Thickness(0, 1, 0, 0)
                        };
                        subBlock.SetResourceReference(TextBlock.ForegroundProperty, "Win10TextSecondaryBrush");
                        contentStack.Children.Add(subBlock);
                    }

                    var cb = new CheckBox
                    {
                        Content = contentStack,
                        Tag = item.Name,
                        IsChecked = selectedSet.Contains(item.Name),
                        Padding = new Thickness(6),
                        Margin = new Thickness(4, 3, 4, 3),
                        HorizontalAlignment = HorizontalAlignment.Stretch
                    };
                    if (cbStyle != null) cb.Style = cbStyle;
                    cb.Click += SkinCheckBox_Click;

                    var rowBorder = new Border
                    {
                        Padding = new Thickness(6, 5, 6, 5),
                        Background = Brushes.Transparent,
                        Child = cb
                    };
                    SkinListPanel.Children.Add(rowBorder);
                }

                if (shown == 0)
                {
                    var empty = new TextBlock
                    {
                        Text = "没有匹配的皮肤",
                        FontSize = 13,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 28, 0, 28)
                    };
                    empty.SetResourceReference(TextBlock.ForegroundProperty, "Win10TextMutedBrush");
                    SkinListPanel.Children.Add(empty);
                }
            }
            finally
            {
                _rebuilding = false;
            }
        }

        private void SkinCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (_rebuilding) return;
            var cb = sender as CheckBox;
            string skinName = cb != null ? cb.Tag as string : null;
            if (string.IsNullOrEmpty(skinName)) return;

            _store.ToggleSkin(skinName, _category);
            RebuildList();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            RebuildList();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            _store.ClearSkins(_category);
            RebuildList();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
