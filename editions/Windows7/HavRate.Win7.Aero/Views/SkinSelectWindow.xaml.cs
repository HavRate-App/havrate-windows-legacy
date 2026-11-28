using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;

namespace HavRate.Win7.Aero.Views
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
            Title = category.GetSelectTitle();
            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) { DialogResult = true; Close(); }
            };
            RebuildList();
        }

        private void RebuildList()
        {
            _rebuilding = true;
            try
            {
                SkinListPanel.Children.Clear();
                string query = (SearchBox.Text ?? string.Empty).Trim();
                var selectedSet = new HashSet<string>(_store.SelectedSkins(_category), StringComparer.Ordinal);

                SummaryText.Text = selectedSet.Count > 0
                    ? string.Format("已选择 {0} / {1} 款", selectedSet.Count, _catalog.Length)
                    : string.Format("共 {0} 款可选（可多选）", _catalog.Length);
                ClearButton.Visibility = selectedSet.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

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
                    var contentStack = new StackPanel { Margin = new Thickness(4, 0, 0, 0) };
                    contentStack.Children.Add(new TextBlock
                    {
                        Text = item.Name,
                        FontSize = 13,
                        FontWeight = FontWeights.Medium,
                        Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E))
                    });
                    if (!string.IsNullOrEmpty(item.Subtitle))
                    {
                        contentStack.Children.Add(new TextBlock
                        {
                            Text = item.Subtitle,
                            FontSize = 11.5,
                            Foreground = new SolidColorBrush(Color.FromRgb(0x55, 0x65, 0x77))
                        });
                    }

                    var cb = new CheckBox
                    {
                        Content = contentStack,
                        Tag = item.Name,
                        IsChecked = selectedSet.Contains(item.Name),
                        VerticalContentAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(6, 5, 6, 5)
                    };
                    cb.Click += SkinCheckBox_Click;
                    SkinListPanel.Children.Add(cb);
                }

                if (shown == 0)
                {
                    SkinListPanel.Children.Add(new TextBlock
                    {
                        Text = "没有匹配的皮肤",
                        FontSize = 13,
                        Foreground = new SolidColorBrush(Color.FromRgb(0x77, 0x88, 0x99)),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 28, 0, 28)
                    });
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
            string name = cb != null ? cb.Tag as string : null;
            if (string.IsNullOrEmpty(name)) return;
            _store.ToggleSkin(name, _category);
            RebuildList();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { RebuildList(); }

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
