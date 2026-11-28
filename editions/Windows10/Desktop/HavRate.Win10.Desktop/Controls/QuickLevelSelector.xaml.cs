using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace HavRate.Win10.Desktop.Controls
{
    public sealed class LevelOption
    {
        public int? Value { get; private set; }
        public string Label { get; private set; }

        public LevelOption(int? value, string label)
        {
            Value = value;
            Label = label;
        }
    }

    public partial class QuickLevelSelector : UserControl
    {
        private readonly List<ToggleButton> _buttons = new List<ToggleButton>();
        private readonly List<LevelOption> _options = new List<LevelOption>();
        private int? _selectedValue;
        private bool _updating;

        public event EventHandler<int?> SelectionChanged;

        public QuickLevelSelector()
        {
            InitializeComponent();
        }

        public void SetOptions(IEnumerable<LevelOption> options, int? selectedValue)
        {
            _options.Clear();
            _buttons.Clear();
            ButtonsPanel.Children.Clear();
            _selectedValue = selectedValue;

            Style chipStyle = TryFindResource("Win10ToggleChipStyle") as Style;

            foreach (LevelOption opt in options)
            {
                _options.Add(opt);
                var btn = new ToggleButton
                {
                    Content = opt.Label,
                    Tag = opt,
                    MinWidth = 42,
                    Margin = new Thickness(0, 0, 6, 6),
                    Padding = new Thickness(10, 5, 10, 5),
                    IsChecked = opt.Value == selectedValue
                };
                if (chipStyle != null)
                {
                    btn.Style = chipStyle;
                }
                btn.Click += OptionButton_Click;
                _buttons.Add(btn);
                ButtonsPanel.Children.Add(btn);
            }
        }

        public void SetSelectedValue(int? value)
        {
            _selectedValue = value;
            _updating = true;
            try
            {
                for (int i = 0; i < _buttons.Count; i++)
                {
                    _buttons[i].IsChecked = _options[i].Value == value;
                }
            }
            finally
            {
                _updating = false;
            }
        }

        private void OptionButton_Click(object sender, RoutedEventArgs e)
        {
            if (_updating) return;
            var btn = sender as ToggleButton;
            if (btn == null) return;
            var opt = btn.Tag as LevelOption;
            if (opt == null) return;

            SetSelectedValue(opt.Value);

            EventHandler<int?> handler = SelectionChanged;
            if (handler != null)
            {
                handler(this, opt.Value);
            }
        }
    }
}
