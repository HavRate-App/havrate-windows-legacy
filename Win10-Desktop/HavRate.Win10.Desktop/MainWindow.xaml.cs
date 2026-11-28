using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using HavRate.Core.Enums;
using HavRate.Core.Store;
using HavRate.Win10.Desktop.Helpers;
using HavRate.Win10.Desktop.Views;

namespace HavRate.Win10.Desktop
{
    public partial class MainWindow : Window
    {
        private const int WM_ENTERSIZEMOVE = 0x0231;
        private const int WM_EXITSIZEMOVE = 0x0232;

        private readonly PureConvertView _pureView = new PureConvertView();
        private readonly AdvancedConvertView _advancedView = new AdvancedConvertView();
        private readonly HistoryView _historyView = new HistoryView();
        private readonly LabView _labView = new LabView();
        private readonly SettingsView _settingsView = new SettingsView();

        private readonly DispatcherTimer _toastTimer;
        private bool _paneUserCollapsed;
        private bool _acrylicActive;

        public MainWindow()
        {
            InitializeComponent();

            _toastTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2.4)
            };
            _toastTimer.Tick += ToastTimer_Tick;

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closed += OnClosed;
            PreviewKeyDown += OnPreviewKeyDown;
        }

        private HavocStore Store { get { return App.Store; } }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            RefreshBackdropForTheme();

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            HwndSource source = HwndSource.FromHwnd(hwnd);
            if (source != null)
            {
                source.AddHook(WndProcHook);
            }
        }

        private IntPtr WndProcHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_ENTERSIZEMOVE && _acrylicActive)
            {
                Win10AcrylicHelper.ApplyBackdrop(this, ThemeHelper.IsCurrentlyDark, useSolidFallbackForDrag: true);
            }
            else if (msg == WM_EXITSIZEMOVE && _acrylicActive)
            {
                Win10AcrylicHelper.ApplyBackdrop(this, ThemeHelper.IsCurrentlyDark, useSolidFallbackForDrag: false);
            }
            return IntPtr.Zero;
        }

        public void RefreshBackdropForTheme()
        {
            bool ok = Win10AcrylicHelper.ApplyBackdrop(this, ThemeHelper.IsCurrentlyDark, useSolidFallbackForDrag: false);
            _acrylicActive = ok;
            if (ok)
            {
                SidebarBorder.SetResourceReference(Border.BackgroundProperty, "Win10SidebarOverlayBrush");
                TitleBarGrid.SetResourceReference(Panel.BackgroundProperty, "Win10TitleBarOverlayBrush");
            }
            else
            {
                SidebarBorder.SetResourceReference(Border.BackgroundProperty, "Win10SidebarSolidBrush");
                TitleBarGrid.SetResourceReference(Panel.BackgroundProperty, "Win10SidebarSolidBrush");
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
            UpdateSidebarWidth();
            UpdateMaximizeButtonGlyph();
        }

        private void OnClosed(object sender, EventArgs e)
        {
            _toastTimer.Stop();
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
                case AppDestination.Pure:
                    PageHost.Content = _pureView;
                    break;
                case AppDestination.Advanced:
                    PageHost.Content = _advancedView;
                    break;
                case AppDestination.History:
                    PageHost.Content = _historyView;
                    break;
                case AppDestination.Lab:
                    PageHost.Content = _labView;
                    break;
                case AppDestination.Settings:
                    PageHost.Content = _settingsView;
                    break;
            }

            NavPureBar.Visibility = destination == AppDestination.Pure ? Visibility.Visible : Visibility.Collapsed;
            NavAdvancedBar.Visibility = destination == AppDestination.Advanced ? Visibility.Visible : Visibility.Collapsed;
            NavHistoryBar.Visibility = destination == AppDestination.History ? Visibility.Visible : Visibility.Collapsed;
            NavLabBar.Visibility = destination == AppDestination.Lab ? Visibility.Visible : Visibility.Collapsed;
            NavSettingsBar.Visibility = destination == AppDestination.Settings ? Visibility.Visible : Visibility.Collapsed;

            UpdateNavHighlight(NavPureBtn, destination == AppDestination.Pure);
            UpdateNavHighlight(NavAdvancedBtn, destination == AppDestination.Advanced);
            UpdateNavHighlight(NavHistoryBtn, destination == AppDestination.History);
            UpdateNavHighlight(NavLabBtn, destination == AppDestination.Lab);
            UpdateNavHighlight(NavSettingsBtn, destination == AppDestination.Settings);
        }

        private static void UpdateNavHighlight(Button button, bool isActive)
        {
            if (isActive)
            {
                button.SetResourceReference(Control.BackgroundProperty, "Win10RevealHoverFillBrush");
            }
            else
            {
                button.ClearValue(Control.BackgroundProperty);
            }
        }

        private void UpdateBadges()
        {
            if (Store == null) return;
            bool compact = IsSidebarCompact();

            int historyCount = Store.HistoryEntries.Count;
            HistoryBadgeText.Text = historyCount > 99 ? "99+" : historyCount.ToString();
            HistoryBadgeBorder.Visibility = (!compact && historyCount > 0) ? Visibility.Visible : Visibility.Collapsed;

            int labCount = Store.ActiveLabFeatureCount;
            LabBadgeText.Text = labCount.ToString();
            LabBadgeBorder.Visibility = (!compact && labCount > 0) ? Visibility.Visible : Visibility.Collapsed;

            PinActiveBadge.Visibility = (!compact && Topmost) ? Visibility.Visible : Visibility.Collapsed;
        }

        private bool IsSidebarCompact()
        {
            return _paneUserCollapsed || ActualWidth < 760;
        }

        private void UpdateSidebarWidth()
        {
            bool compact = IsSidebarCompact();
            SidebarColumn.Width = compact ? new GridLength(48) : new GridLength(216);

            Visibility labelVis = compact ? Visibility.Collapsed : Visibility.Visible;
            NavPureLabel.Visibility = labelVis;
            NavAdvancedLabel.Visibility = labelVis;
            NavHistoryLabel.Visibility = labelVis;
            NavPinTopLabel.Visibility = labelVis;
            NavLabLabel.Visibility = labelVis;
            NavSettingsLabel.Visibility = labelVis;

            UpdateBadges();
        }

        private void ToggleAlwaysOnTop()
        {
            Topmost = !Topmost;
            NavPinTopBar.Visibility = Topmost ? Visibility.Visible : Visibility.Collapsed;
            NavPinTopIcon.Text = Topmost ? "\uE77A" : "\uE718";
            NavPinTopLabel.Text = Topmost ? "取消置顶" : "窗口置顶";
            UpdateNavHighlight(NavPinTopBtn, Topmost);
            UpdateBadges();
            ShowToast(Topmost ? "窗口已置顶" : "已取消窗口置顶");
        }

        public void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            ToastMessageText.Text = message;
            ToastBanner.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void ToastTimer_Tick(object sender, EventArgs e)
        {
            _toastTimer.Stop();
            ToastBanner.Visibility = Visibility.Collapsed;
        }

        private void DismissToastButton_Click(object sender, RoutedEventArgs e)
        {
            _toastTimer.Stop();
            ToastBanner.Visibility = Visibility.Collapsed;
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
                    ToggleAlwaysOnTop();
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

        private void Window_StateChanged(object sender, EventArgs e)
        {
            UpdateMaximizeButtonGlyph();
        }

        private void UpdateMaximizeButtonGlyph()
        {
            if (WindowState == WindowState.Maximized)
            {
                OuterFrameBorder.BorderThickness = new Thickness(0);
                OuterFrameBorder.Margin = new Thickness(7);
                MaximizeRestoreButton.Content = "\uE923";
                MaximizeRestoreButton.ToolTip = "向下还原";
            }
            else
            {
                OuterFrameBorder.BorderThickness = new Thickness(1);
                OuterFrameBorder.Margin = new Thickness(0);
                MaximizeRestoreButton.Content = "\uE922";
                MaximizeRestoreButton.ToolTip = "最大化";
            }
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateSidebarWidth();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeRestoreButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void TogglePaneButton_Click(object sender, RoutedEventArgs e)
        {
            _paneUserCollapsed = !_paneUserCollapsed;
            UpdateSidebarWidth();
        }

        private void NavPureBtn_Click(object sender, RoutedEventArgs e) { NavigateTo(AppDestination.Pure); }
        private void NavAdvancedBtn_Click(object sender, RoutedEventArgs e) { NavigateTo(AppDestination.Advanced); }
        private void NavHistoryBtn_Click(object sender, RoutedEventArgs e) { NavigateTo(AppDestination.History); }
        private void NavPinTopBtn_Click(object sender, RoutedEventArgs e) { ToggleAlwaysOnTop(); }
        private void NavLabBtn_Click(object sender, RoutedEventArgs e) { NavigateTo(AppDestination.Lab); }
        private void NavSettingsBtn_Click(object sender, RoutedEventArgs e) { NavigateTo(AppDestination.Settings); }
    }
}
