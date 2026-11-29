using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using HavRate.Core.Enums;
using HavRate.Core.Store;
using HavRate.Win7.Aero.Helpers;
using HavRate.Win7.Aero.Views;

namespace HavRate.Win7.Aero
{
    public partial class MainWindow : Window
    {
        private const string DefaultStatusHint = "纯本地离线模式 · Ctrl+1~5 切页 · Ctrl+Shift+C 复制金额 · Ctrl+Alt+C 复制备注";

        private readonly PureConvertView _pureView = new PureConvertView();
        private readonly AdvancedConvertView _advancedView = new AdvancedConvertView();
        private readonly HistoryView _historyView = new HistoryView();
        private readonly LabView _labView = new LabView();
        private readonly SettingsView _settingsView = new SettingsView();
        private readonly DispatcherTimer _statusTimer;

        public MainWindow()
        {
            InitializeComponent();

            _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.8) };
            _statusTimer.Tick += (s, e) =>
            {
                _statusTimer.Stop();
                StatusText.Text = DefaultStatusHint;
                StatusText.Foreground = new SolidColorBrush(Color.FromRgb(0x35, 0x52, 0x73));
            };

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closed += OnClosed;
            PreviewKeyDown += OnPreviewKeyDown;
        }

        private HavocStore Store { get { return App.Store; } }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            if (AeroGlassHelper.TryExtendTopAeroGlass(this, 38))
            {
                AeroGlassHeaderBorder.Background = Brushes.Transparent;
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (Store != null)
            {
                Store.StateChanged -= OnStoreStateChanged;
                Store.StateChanged += OnStoreStateChanged;
                NavigateTo(Store.CurrentDestination);
                UpdateBadges();
            }
        }

        private void OnClosed(object sender, EventArgs e)
        {
            _statusTimer.Stop();
            if (Store != null)
            {
                Store.StateChanged -= OnStoreStateChanged;
            }
        }

        private void OnStoreStateChanged(object sender, EventArgs e)
        {
            UpdateBadges();
        }

        public void NavigateTo(AppDestination destination)
        {
            if (Store != null)
            {
                Store.CurrentDestination = destination;
            }

            switch (destination)
            {
                case AppDestination.Pure: PageHost.Content = _pureView; break;
                case AppDestination.Advanced: PageHost.Content = _advancedView; break;
                case AppDestination.History: PageHost.Content = _historyView; break;
                case AppDestination.Lab: PageHost.Content = _labView; break;
                case AppDestination.Settings: PageHost.Content = _settingsView; break;
            }

            SetNavSelected(NavPureBtn, destination == AppDestination.Pure);
            SetNavSelected(NavAdvancedBtn, destination == AppDestination.Advanced);
            SetNavSelected(NavHistoryBtn, destination == AppDestination.History);
            SetNavSelected(NavLabBtn, destination == AppDestination.Lab);
            SetNavSelected(NavSettingsBtn, destination == AppDestination.Settings);
        }

        private void SetNavSelected(Button btn, bool selected)
        {
            if (selected)
            {
                btn.Background = (Brush)FindResource("AeroSelectedPillBg");
                btn.BorderBrush = new SolidColorBrush(Color.FromRgb(0x7D, 0xA2, 0xCE));
                btn.FontWeight = FontWeights.SemiBold;
            }
            else
            {
                btn.Background = Brushes.Transparent;
                btn.BorderBrush = Brushes.Transparent;
                btn.FontWeight = FontWeights.Normal;
            }
        }

        private void UpdateBadges()
        {
            if (Store == null) return;
            int historyCount = Store.HistoryEntries.Count;
            HistoryBadgeText.Text = historyCount > 99 ? "99+" : historyCount.ToString();
            HistoryBadgeBorder.Visibility = historyCount > 0 ? Visibility.Visible : Visibility.Collapsed;

            int labCount = Store.ActiveLabFeatureCount;
            LabBadgeText.Text = labCount.ToString();
            LabBadgeBorder.Visibility = labCount > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            StatusText.Text = "✓ " + message;
            StatusText.Foreground = (Brush)FindResource("AeroSuccessBrush");
            _statusTimer.Stop();
            _statusTimer.Start();
        }

        private void TogglePinTop()
        {
            Topmost = !Topmost;
            PinTopToggle.IsChecked = Topmost;
            PinTopLabel.Text = Topmost ? "已置顶" : "窗口置顶";
            ShowToast(Topmost ? "窗口已置顶" : "已取消窗口置顶");
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            ModifierKeys mods = Keyboard.Modifiers;
            if ((mods & ModifierKeys.Control) == 0) return;

            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            bool shift = (mods & ModifierKeys.Shift) != 0;
            bool alt = (mods & ModifierKeys.Alt) != 0;

            if (!shift && !alt)
            {
                switch (key)
                {
                    case Key.D1: NavigateTo(AppDestination.Pure); e.Handled = true; return;
                    case Key.D2: NavigateTo(AppDestination.Advanced); e.Handled = true; return;
                    case Key.D3: NavigateTo(AppDestination.History); e.Handled = true; return;
                    case Key.D4: NavigateTo(AppDestination.Lab); e.Handled = true; return;
                    case Key.D5: NavigateTo(AppDestination.Settings); e.Handled = true; return;
                }
            }

            if (shift && !alt)
            {
                if (key == Key.C)
                {
                    if (ReferenceEquals(PageHost.Content, _pureView)) _pureView.CopyPrimary();
                    else if (ReferenceEquals(PageHost.Content, _advancedView)) _advancedView.CopyAmount();
                    e.Handled = true;
                }
                else if (key == Key.R)
                {
                    if (ReferenceEquals(PageHost.Content, _pureView)) _pureView.ResetCurrent();
                    else if (ReferenceEquals(PageHost.Content, _advancedView)) _advancedView.ResetCurrent();
                    e.Handled = true;
                }
                else if (key == Key.T)
                {
                    TogglePinTop();
                    e.Handled = true;
                }
            }
            else if (alt && !shift && key == Key.C)
            {
                if (ReferenceEquals(PageHost.Content, _pureView)) _pureView.CopyRemark();
                else if (ReferenceEquals(PageHost.Content, _advancedView)) _advancedView.CopyRemark();
                e.Handled = true;
            }
        }

        private void CmdCopyAmount_Click(object sender, RoutedEventArgs e)
        {
            if (ReferenceEquals(PageHost.Content, _pureView)) _pureView.CopyPrimary();
            else if (ReferenceEquals(PageHost.Content, _advancedView)) _advancedView.CopyAmount();
        }

        private void CmdCopyRemark_Click(object sender, RoutedEventArgs e)
        {
            if (ReferenceEquals(PageHost.Content, _pureView)) _pureView.CopyRemark();
            else if (ReferenceEquals(PageHost.Content, _advancedView)) _advancedView.CopyRemark();
        }

        private void CmdReset_Click(object sender, RoutedEventArgs e)
        {
            if (ReferenceEquals(PageHost.Content, _pureView)) _pureView.ResetCurrent();
            else if (ReferenceEquals(PageHost.Content, _advancedView)) _advancedView.ResetCurrent();
        }

        private void PinTopToggle_Click(object sender, RoutedEventArgs e) { TogglePinTop(); }
        private void NavPureBtn_Click(object sender, RoutedEventArgs e) { NavigateTo(AppDestination.Pure); }
        private void NavAdvancedBtn_Click(object sender, RoutedEventArgs e) { NavigateTo(AppDestination.Advanced); }
        private void NavHistoryBtn_Click(object sender, RoutedEventArgs e) { NavigateTo(AppDestination.History); }
        private void NavLabBtn_Click(object sender, RoutedEventArgs e) { NavigateTo(AppDestination.Lab); }
        private void NavSettingsBtn_Click(object sender, RoutedEventArgs e) { NavigateTo(AppDestination.Settings); }
    }
}
