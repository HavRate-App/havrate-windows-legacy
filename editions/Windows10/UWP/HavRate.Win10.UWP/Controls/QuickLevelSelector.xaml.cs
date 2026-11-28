using System;
using System.Collections.Generic;
using System.Linq;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;

namespace HavRate.Win10.UWP.Controls
{
    public sealed partial class QuickLevelSelector : UserControl
    {
        private int[] _primaryOptions = new int[0];
        private int[] _secondaryOptions = new int[0];
        private string _secondaryLabel = string.Empty;
        private string _unitSuffix = string.Empty;
        private int _selectedValue;
        private bool _isSyncing;

        private readonly List<KeyValuePair<int, ToggleButton>> _primaryButtons = new List<KeyValuePair<int, ToggleButton>>();
        private readonly List<KeyValuePair<int, ToggleMenuFlyoutItem>> _secondaryItems = new List<KeyValuePair<int, ToggleMenuFlyoutItem>>();

        public event EventHandler<int> SelectionChanged;

        public QuickLevelSelector()
        {
            InitializeComponent();
        }

        public void Configure(
            string title,
            string subtitle,
            int[] primaryOptions,
            int[] secondaryOptions,
            string secondaryLabel,
            string unitSuffix,
            int selectedValue)
        {
            TitleText.Text = title;
            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                SubtitleText.Text = subtitle;
                SubtitleText.Visibility = Visibility.Visible;
            }
            else
            {
                SubtitleText.Visibility = Visibility.Collapsed;
            }

            _primaryOptions = primaryOptions ?? new int[0];
            _secondaryOptions = secondaryOptions ?? new int[0];
            _secondaryLabel = secondaryLabel ?? string.Empty;
            _unitSuffix = unitSuffix ?? string.Empty;
            _selectedValue = selectedValue;

            RebuildControls();
            SyncSelectionVisuals();
        }

        public void SetSelectedValue(int value)
        {
            _selectedValue = value;
            SyncSelectionVisuals();
        }

        private void RebuildControls()
        {
            PrimaryButtonsGrid.Children.Clear();
            PrimaryButtonsGrid.ColumnDefinitions.Clear();
            _primaryButtons.Clear();

            object styleObj;
            Style toggleStyle = Application.Current.Resources.TryGetValue("Win10RevealToggleStyle", out styleObj)
                ? styleObj as Style
                : null;

            for (int i = 0; i < _primaryOptions.Length; i++)
            {
                PrimaryButtonsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                int option = _primaryOptions[i];
                var btn = new ToggleButton
                {
                    Content = option + _unitSuffix,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    MinHeight = 34
                };
                if (toggleStyle != null) btn.Style = toggleStyle;
                btn.Click += (s, e) =>
                {
                    if (_isSyncing) return;
                    _selectedValue = option;
                    SyncSelectionVisuals();
                    EventHandler<int> handler = SelectionChanged;
                    if (handler != null) handler(this, option);
                };
                Grid.SetColumn(btn, i);
                PrimaryButtonsGrid.Children.Add(btn);
                _primaryButtons.Add(new KeyValuePair<int, ToggleButton>(option, btn));
            }

            var flyout = new MenuFlyout();
            _secondaryItems.Clear();
            for (int i = 0; i < _secondaryOptions.Length; i++)
            {
                int captured = _secondaryOptions[i];
                var item = new ToggleMenuFlyoutItem
                {
                    Text = captured + _unitSuffix
                };
                item.Click += (s, e) =>
                {
                    if (_isSyncing) return;
                    _selectedValue = captured;
                    SyncSelectionVisuals();
                    EventHandler<int> handler = SelectionChanged;
                    if (handler != null) handler(this, captured);
                };
                flyout.Items.Add(item);
                _secondaryItems.Add(new KeyValuePair<int, ToggleMenuFlyoutItem>(captured, item));
            }
            SecondaryDropDown.Flyout = flyout;
            SecondaryDropDown.Visibility = _secondaryOptions.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SyncSelectionVisuals()
        {
            _isSyncing = true;
            try
            {
                SelectedValueText.Text = _selectedValue + _unitSuffix;
                foreach (KeyValuePair<int, ToggleButton> pair in _primaryButtons)
                {
                    pair.Value.IsChecked = pair.Key == _selectedValue;
                }

                bool secondarySelected = _secondaryOptions.Contains(_selectedValue);
                SecondaryButtonText.Text = secondarySelected ? (_selectedValue + _unitSuffix) : _secondaryLabel;

                foreach (KeyValuePair<int, ToggleMenuFlyoutItem> pair in _secondaryItems)
                {
                    pair.Value.IsChecked = pair.Key == _selectedValue;
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }
    }
}
