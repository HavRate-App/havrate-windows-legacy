using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace HavRate.Win7.Aero.Controls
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

    public delegate void LevelSelectionChangedHandler(object sender, int? value);

    public partial class QuickLevelSelector : UserControl
    {
        private readonly List<ToggleButton> _buttons = new List<ToggleButton>();
        private readonly List<LevelOption> _options = new List<LevelOption>();
        private bool _updating;

        public event LevelSelectionChangedHandler SelectionChanged;

        public QuickLevelSelector()
        {
            InitializeComponent();
        }

        public void SetOptions(IEnumerable<LevelOption> options, int? selectedValue)
        {
            _options.Clear();
            _buttons.Clear();
            ButtonsPanel.Children.Clear();

            Style chipStyle = TryFindResource("AeroToggleChipStyle") as Style;

            foreach (LevelOption opt in options)
            {
                _options.Add(opt);
                var btn = new ToggleButton
                {
                    Content = opt.Label,
                    Tag = opt,
                    MinWidth = 46,
                    Margin = new Thickness(0, 0, 6, 6),
                    Padding = new Thickness(10, 4, 10, 4),
                    IsChecked = opt.Value == selectedValue
                };
                if (chipStyle != null) btn.Style = chipStyle;
                btn.Click += OptionButton_Click;
                _buttons.Add(btn);
                ButtonsPanel.Children.Add(btn);
            }
        }

        public void SetSelectedValue(int? value)
        {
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
            var opt = btn != null ? btn.Tag as LevelOption : null;
            if (opt == null) return;

            SetSelectedValue(opt.Value);
            LevelSelectionChangedHandler handler = SelectionChanged;
            if (handler != null) handler(this, opt.Value);
        }
    }
}
