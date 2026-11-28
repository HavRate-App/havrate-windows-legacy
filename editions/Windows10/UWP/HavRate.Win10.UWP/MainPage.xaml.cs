using System;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using HavRate.Win10.UWP.Helpers;
using HavRate.Win10.UWP.Views;
using Windows.ApplicationModel.Core;
using Windows.Foundation;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media.Animation;
using muxc = Microsoft.UI.Xaml.Controls;

namespace HavRate.Win10.UWP
{
    public sealed partial class MainPage : Page
    {
        private readonly HavocStore _store = App.Store;
        private readonly ToastService _toast = App.Toast;
        private readonly DispatcherTimer _toastTimer;
        private bool _isSyncingNav;
        private bool _isCompactOverlay;

        public MainPage()
        {
            InitializeComponent();

            CoreApplication.GetCurrentView().TitleBar.ExtendViewIntoTitleBar = true;
            Window.Current.SetTitleBar(AppTitleBar);

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.4) };
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                ToastInfoBar.IsOpen = false;
            };

            Loaded += MainPage_Loaded;
            Unloaded += MainPage_Unloaded;
            ActualThemeChanged += (s, e) =>
            {
                ThemeHelper.UpdateTitleBarColors(ActualTheme);
                SyncPinTopVisuals();
            };
        }

        private void MainPage_Loaded(object sender, RoutedEventArgs e)
        {
            _store.StateChanged += Store_StateChanged;
            _store.ThemeChanged += Store_ThemeChanged;
            _toast.MessageRequested += Toast_MessageRequested;

            ThemeHelper.ApplyTheme(this, _store.ThemeMode);
            SyncBadges();
            SyncPinTopVisuals();
            NavigateTo(_store.CurrentDestination, false);
        }

        private void MainPage_Unloaded(object sender, RoutedEventArgs e)
        {
            _toastTimer.Stop();
            _store.StateChanged -= Store_StateChanged;
            _store.ThemeChanged -= Store_ThemeChanged;
            _toast.MessageRequested -= Toast_MessageRequested;
        }

        private void Store_ThemeChanged(object sender, EventArgs e)
        {
            ThemeHelper.ApplyTheme(this, _store.ThemeMode);
            SyncPinTopVisuals();
        }

        private void Store_StateChanged(object sender, EventArgs e)
        {
            SyncBadges();
        }

        private void Toast_MessageRequested(object sender, ToastMessageEventArgs e)
        {
            ToastInfoBar.Severity = e.Kind == ToastKind.Success
                ? muxc.InfoBarSeverity.Success
                : muxc.InfoBarSeverity.Informational;
            ToastInfoBar.Message = e.Message;
            ToastInfoBar.IsOpen = true;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void SyncBadges()
        {
            int historyCount = _store.HistoryEntries.Count;
            HistoryBadge.Value = historyCount;
            HistoryBadge.Visibility = historyCount > 0 ? Visibility.Visible : Visibility.Collapsed;

            int labCount = _store.ActiveLabFeatureCount;
            LabBadge.Value = labCount;
            LabBadge.Visibility = labCount > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void ToggleCompactOverlayAsync()
        {
            ApplicationView view = ApplicationView.GetForCurrentView();
            if (!view.IsViewModeSupported(ApplicationViewMode.CompactOverlay))
            {
                _toast.Show("当前系统视图模式不支持画中画置顶", ToastKind.Informational);
                return;
            }

            if (view.ViewMode == ApplicationViewMode.CompactOverlay)
            {
                bool exited = await view.TryEnterViewModeAsync(ApplicationViewMode.Default);
                _isCompactOverlay = !exited;
            }
            else
            {
                ViewModePreferences prefs = ViewModePreferences.CreateDefault(ApplicationViewMode.CompactOverlay);
                prefs.CustomSize = new Size(420, 480);
                bool entered = await view.TryEnterViewModeAsync(ApplicationViewMode.CompactOverlay, prefs);
                _isCompactOverlay = entered;
            }

            SyncPinTopVisuals();
            _toast.Show(_isCompactOverlay ? "已进入画中画置顶模式" : "已退出画中画置顶模式", ToastKind.Informational);
        }

        private void SyncPinTopVisuals()
        {
            NavItemPinTop.Content = _isCompactOverlay ? "退出置顶" : "画中画置顶";
            PinTopIcon.Glyph = _isCompactOverlay ? "\uE77A" : "\uE718";
            PinTopBadge.Visibility = _isCompactOverlay ? Visibility.Visible : Visibility.Collapsed;
            if (_isCompactOverlay)
            {
                PinTopIcon.Foreground = ThemeHelper.GetThemeBrush(this, "SystemControlForegroundAccentBrush");
            }
            else
            {
                PinTopIcon.ClearValue(IconElement.ForegroundProperty);
            }
        }

        private void NavView_ItemInvoked(muxc.NavigationView sender, muxc.NavigationViewItemInvokedEventArgs args)
        {
            if (args.InvokedItemContainer == NavItemPinTop)
            {
                ToggleCompactOverlayAsync();
            }
        }

        private void NavView_SelectionChanged(muxc.NavigationView sender, muxc.NavigationViewSelectionChangedEventArgs args)
        {
            if (_isSyncingNav) return;
            var item = args.SelectedItemContainer as muxc.NavigationViewItem;
            string tag = item != null ? item.Tag as string : null;
            if (tag == null) return;

            AppDestination dest;
            switch (tag)
            {
                case "Advanced": dest = AppDestination.Advanced; break;
                case "History": dest = AppDestination.History; break;
                case "Lab": dest = AppDestination.Lab; break;
                case "Settings": dest = AppDestination.Settings; break;
                default: dest = AppDestination.Pure; break;
            }
            NavigateTo(dest, true);
        }

        private void NavigateTo(AppDestination destination, bool animate)
        {
            _store.CurrentDestination = destination;

            Type pageType;
            switch (destination)
            {
                case AppDestination.Advanced: pageType = typeof(AdvancedConvertPage); break;
                case AppDestination.History: pageType = typeof(HistoryPage); break;
                case AppDestination.Lab: pageType = typeof(LabPage); break;
                case AppDestination.Settings: pageType = typeof(SettingsPage); break;
                default: pageType = typeof(PureConvertPage); break;
            }

            _isSyncingNav = true;
            try
            {
                switch (destination)
                {
                    case AppDestination.Advanced: NavView.SelectedItem = NavItemAdvanced; break;
                    case AppDestination.History: NavView.SelectedItem = NavItemHistory; break;
                    case AppDestination.Lab: NavView.SelectedItem = NavItemLab; break;
                    case AppDestination.Settings: NavView.SelectedItem = NavItemSettings; break;
                    default: NavView.SelectedItem = NavItemPure; break;
                }
            }
            finally
            {
                _isSyncingNav = false;
            }

            if (ContentFrame.CurrentSourcePageType != pageType)
            {
                NavigationTransitionInfo transition = animate
                    ? (NavigationTransitionInfo)new EntranceNavigationTransitionInfo()
                    : new SuppressNavigationTransitionInfo();
                ContentFrame.Navigate(pageType, null, transition);
            }
        }

        private void Shortcut_NavPure(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            NavigateTo(AppDestination.Pure, true);
            args.Handled = true;
        }

        private void Shortcut_NavAdvanced(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            NavigateTo(AppDestination.Advanced, true);
            args.Handled = true;
        }

        private void Shortcut_NavHistory(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            NavigateTo(AppDestination.History, true);
            args.Handled = true;
        }

        private void Shortcut_NavLab(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            NavigateTo(AppDestination.Lab, true);
            args.Handled = true;
        }

        private void Shortcut_NavSettings(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            NavigateTo(AppDestination.Settings, true);
            args.Handled = true;
        }

        private void Shortcut_CopyPrimary(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            if (_store.CurrentDestination == AppDestination.Pure)
            {
                CalcState state = _store.PureCalcState;
                if (state.IsValid)
                {
                    ClipboardHelper.CopyText(state.RmbFormatted);
                    _store.RecordHistory(state.RmbFormatted, state.Remark);
                    _toast.Show(_store.AutoSaveHistory ? "已复制金额并保存到折算历史" : "已复制金额到剪贴板");
                }
            }
            else if (_store.CurrentDestination == AppDestination.Advanced)
            {
                CalcState state = _store.AdvancedCalcState;
                if (state.IsValid)
                {
                    ClipboardHelper.CopyText(state.Remark);
                    _store.RecordHistory(state.RmbFormatted, state.Remark);
                    _toast.Show(_store.AutoSaveHistory ? "已复制备注并保存到折算历史" : "已复制备注到剪贴板");
                }
            }
            args.Handled = true;
        }

        private void Shortcut_CopyRemark(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            CalcState active = null;
            if (_store.CurrentDestination == AppDestination.Pure) active = _store.PureCalcState;
            else if (_store.CurrentDestination == AppDestination.Advanced) active = _store.AdvancedCalcState;

            if (active != null && active.IsValid)
            {
                ClipboardHelper.CopyText(active.Remark);
                _store.RecordHistory(active.RmbFormatted, active.Remark);
                _toast.Show(_store.AutoSaveHistory ? "已复制备注并保存到折算历史" : "已复制备注到剪贴板");
            }
            args.Handled = true;
        }

        private void Shortcut_ResetPage(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            if (_store.CurrentDestination == AppDestination.Pure)
            {
                _store.ResetPure();
                _toast.Show("已重置纯币折算", ToastKind.Informational);
            }
            else if (_store.CurrentDestination == AppDestination.Advanced)
            {
                _store.ResetAdvanced();
                _toast.Show("已重置进阶折算", ToastKind.Informational);
            }
            args.Handled = true;
        }

        private void Shortcut_ToggleCompactOverlay(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            ToggleCompactOverlayAsync();
            args.Handled = true;
        }
    }
}
