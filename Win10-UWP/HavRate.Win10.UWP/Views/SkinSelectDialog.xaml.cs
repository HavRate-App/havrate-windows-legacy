using System;
using System.Collections.Generic;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.Win10.UWP.Helpers;
using Windows.UI.Text;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace HavRate.Win10.UWP.Views
{
    public sealed partial class SkinSelectDialog : ContentDialog
    {
        private readonly HavocStore _store;
        private readonly SkinCategory _category;
        private string _searchQuery = string.Empty;
        private bool _isSyncing;

        public SkinSelectDialog(HavocStore store, SkinCategory category)
        {
            _store = store;
            _category = category;
            InitializeComponent();
            RefreshAll();
        }

        private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            _searchQuery = sender.Text ?? string.Empty;
            RefreshAll();
        }

        private void OwnedToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (_isSyncing) return;
            _store.SetHasSkin(OwnedToggle.IsOn, _category);
            RefreshAll();
        }

        private void OnClearClicked(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            args.Cancel = true;
            _store.ClearSkins(_category);
            RefreshAll();
        }

        private void RefreshAll()
        {
            _isSyncing = true;
            try
            {
                bool hasSkin = _store.HasSkin(_category);
                IList<string> selectedNames = _store.SelectedSkins(_category);
                var selectedSet = new HashSet<string>(selectedNames, StringComparer.Ordinal);
                string label = _category.GetLabel();

                Title = selectedNames.Count == 0
                    ? _category.GetSelectTitle()
                    : _category.GetSelectTitle() + "（" + selectedNames.Count + "）";

                IsSecondaryButtonEnabled = selectedNames.Count > 0;

                bool isSearching = !string.IsNullOrWhiteSpace(_searchQuery);
                OwnershipBanner.Visibility = isSearching ? Visibility.Collapsed : Visibility.Visible;

                OwnedToggleLabel.Text = "拥有" + label;
                OwnedToggle.IsOn = hasSkin;
                OwnershipHintText.Text = hasSkin
                    ? (selectedNames.Count == 0
                        ? "未勾选具体款式时，备注将显示为「" + label + ":有」。"
                        : "已选：" + string.Join("、", selectedNames))
                    : "关闭状态备注将记为无；直接勾选下方皮肤也会自动开启。";

                SkinCatalogItem[] catalog = SkinCatalog.GetCatalog(_category);
                string query = _searchQuery.Trim();
                var filtered = new List<SkinCatalogItem>();
                for (int i = 0; i < catalog.Length; i++)
                {
                    SkinCatalogItem item = catalog[i];
                    if (query.Length == 0
                        || item.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                        || item.Subtitle.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        filtered.Add(item);
                    }
                }

                SkinListPanel.Children.Clear();
                if (filtered.Count == 0)
                {
                    EmptySearchPanel.Visibility = Visibility.Visible;
                    EmptySearchText.Text = "没有与“" + query + "”匹配的皮肤";
                    return;
                }

                EmptySearchPanel.Visibility = Visibility.Collapsed;

                Brush cardFill = ThemeHelper.GetThemeBrush(this, "Win10CardFillBrush");
                Brush cardStroke = ThemeHelper.GetThemeBrush(this, "Win10CardBorderBrush");
                Brush selectedFill = ThemeHelper.GetThemeBrush(this, "Win10BadgeFillBrush");
                Brush primaryText = ThemeHelper.GetThemeBrush(this, "SystemControlForegroundBaseHighBrush");
                Brush secondaryText = ThemeHelper.GetThemeBrush(this, "SystemControlForegroundBaseMediumBrush");
                Brush accentBrush = ThemeHelper.GetThemeBrush(this, "SystemControlForegroundAccentBrush");

                for (int i = 0; i < filtered.Count; i++)
                {
                    SkinCatalogItem item = filtered[i];
                    bool isSelected = hasSkin && selectedSet.Contains(item.Name);
                    string skinName = item.Name;

                    var rowGrid = new Grid { ColumnSpacing = 12 };
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    var checkIcon = new FontIcon
                    {
                        FontFamily = new FontFamily("Segoe MDL2 Assets"),
                        Glyph = isSelected ? "\uE73A" : "\uE739",
                        FontSize = 18,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = isSelected ? accentBrush : secondaryText
                    };
                    Grid.SetColumn(checkIcon, 0);
                    rowGrid.Children.Add(checkIcon);

                    var textStack = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
                    textStack.Children.Add(new TextBlock
                    {
                        Text = item.Name,
                        FontSize = 14,
                        FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Normal,
                        Foreground = primaryText
                    });
                    textStack.Children.Add(new TextBlock
                    {
                        Text = item.Subtitle,
                        FontSize = 12,
                        Foreground = secondaryText
                    });
                    Grid.SetColumn(textStack, 1);
                    rowGrid.Children.Add(textStack);

                    var button = new Button
                    {
                        Content = rowGrid,
                        HorizontalAlignment = HorizontalAlignment.Stretch,
                        HorizontalContentAlignment = HorizontalAlignment.Stretch,
                        Padding = new Thickness(12, 9, 12, 9),
                        CornerRadius = new CornerRadius(0),
                        Background = isSelected ? selectedFill : cardFill,
                        BorderBrush = isSelected ? accentBrush : cardStroke,
                        BorderThickness = new Thickness(1)
                    };
                    button.Click += (s, e) =>
                    {
                        _store.ToggleSkin(skinName, _category);
                        RefreshAll();
                    };

                    SkinListPanel.Children.Add(button);
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }
    }
}
