using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using PADMA.Core.Enums;
using PADMA.Core.Services;
using PADMA.Core.Utilities;
using PADMA.UI;
using PADMA.UI.Services;
using PADMA.UI.ViewModels;
using System.Globalization;

namespace PADMA.Pages
{
    public partial class MainPage : ContentPage
    {
        private CalendarViewModel Vm => BindingContext as CalendarViewModel;
        private bool _needsRefreshAfterConfig = false;
        private bool _notificationsPermissionChecked;

        private bool _firstRunHintChecked = false;
        private bool _isMonthPopupOpen;

        public MainPage()
        {
            InitializeComponent();
            SetUpSystemBarPadding();

            if (BindingContext is not CalendarViewModel)
                BindingContext = new CalendarViewModel();

            // Culture initialization
            Vm.InitializeCulture();
            var culture = Vm.CurrentCulture ?? CultureInfo.CurrentCulture;
            var popup = new MonthPickerPopup(culture, Vm.Year, Vm.Month);
            var dayService = ServiceLocator.Services.GetService<IDayComputationService>();

            AppMessenger.Unsubscribe<object>(this, "SettingsChanged");
            AppMessenger.Subscribe<object>(this, "SettingsChanged", _ =>
            {
                dayService?.InvalidateAll();
                _needsRefreshAfterConfig = true;

                if (Shell.Current is AppShell shell)
                    shell.RefreshFlyoutTitles();
            });
            
            AppMessenger.Unsubscribe<object>(this, "ProfileChanged");
            AppMessenger.Subscribe<object>(this, "ProfileChanged", _ =>
            {
                dayService?.InvalidateAll();

                Vm?.ReloadCultureAndRefresh();
                UpdateDaysHeader();
            });

            AppMessenger.Unsubscribe<object>(this, "UserEventsChanged");
            AppMessenger.Subscribe<object>(this, "UserEventsChanged", _ =>
            {
                Vm?.RebuildCurrentMonth(); // пересоберёт Days, и HasUserEvents подтянется из кеша
                UpdateDaysHeader();
            });

            AddToolbarButtons();
            UpdateDaysHeader();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            ApplySystemBarPadding();

            if (!_notificationsPermissionChecked)
            {
                _notificationsPermissionChecked = true;

                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    #if ANDROID
                        try
                        {
                            var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
                            if (status != PermissionStatus.Granted)
                                await Permissions.RequestAsync<Permissions.PostNotifications>();
                        }
                        catch { }
                    #endif

                    try
                    {
                        var provider = ServiceLocator.Services.GetService<ILocalNotificationProvider>();
                        if (provider != null)
                            await provider.EnsurePermissionsAsync();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[PADMA] EnsurePermissions error: {ex.Message}");
                    }
                });
            }

            if (_needsRefreshAfterConfig)
            {
                _needsRefreshAfterConfig = false; // drop flag to avoid infinitive loops

                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    // allow UI to settle before doing heavy work
                    await Task.Yield();

                    // refresh data cache
                    var db = ServiceLocator.Services.GetService<DatabaseService>();
                    DataCache.Instance.Refresh(db);

                    Vm?.ReloadCultureAndRefresh();
                    UpdateDaysHeader();
                });
            }

            if (!_firstRunHintChecked)
            {
                _firstRunHintChecked = true;
                await Task.Delay(100);
                await CheckAndShowFirstRunHintAsync();
            }
        }

        private async Task CheckAndShowFirstRunHintAsync()
        {
            var profiles = DataCache.Instance.ProfileList;
            var lang = DataCache.Instance.CurrentLanguageCode;

            bool hasProfiles = profiles?.Any() == true;
            bool hasActiveProfile = profiles?.Any(p => p.Checked) == true;

            if (!hasProfiles || !hasActiveProfile)
            {
                await DisplayAlert(
                    Localization.GetLocalizedText("Welcome!", lang),
                    $"{Localization.GetLocalizedText("Welcome to PADma!", lang)}\n\n{Localization.GetLocalizedText("CreateProfileHint", lang)}",
                    "OK");
            }
        }

        // WHY OUR OWN SYSTEM BAR PADDING (Android, 2026-12-07):
        // With MAUI 10 the page is laid out edge-to-edge (under the navigation bar) and the root
        // Grid's safe-area padding only arrives ~0.5 s later, after the first, expensive layout of
        // all month cells. The cell height is derived from the CollectionView height, so the whole
        // calendar was first drawn too tall (last row under the nav bar) and then visibly shrank by
        // the nav bar height every time the calendar was shown, laying out every cell twice.
        // The window insets are already known when the page is shown, so the root Grid ignores
        // MAUI's late safe area and gets the system bar padding up front instead.
        private void SetUpSystemBarPadding()
        {
#if ANDROID
            RootGrid.SafeAreaEdges = SafeAreaEdges.None;
            ApplySystemBarPadding();
#endif
        }

        private void ApplySystemBarPadding()
        {
#if ANDROID
            var decorView = Platform.CurrentActivity?.Window?.DecorView;
            if (decorView == null)
                return;

            var windowInsets = AndroidX.Core.View.ViewCompat.GetRootWindowInsets(decorView);
            if (windowInsets == null)
                return; // not attached yet (cold start): applied again from OnSizeAllocated

            var bars = windowInsets.GetInsets(
                AndroidX.Core.View.WindowInsetsCompat.Type.SystemBars() |
                AndroidX.Core.View.WindowInsetsCompat.Type.DisplayCutout());

            var density = DeviceDisplay.Current.MainDisplayInfo.Density;
            if (density <= 0)
                density = 1;

            // Top is covered by the Shell toolbar; only the sides and the bottom touch system bars.
            var padding = new Thickness(
                bars.Left / density,
                0,
                bars.Right / density,
                bars.Bottom / density);

            if (RootGrid.Padding != padding)
                RootGrid.Padding = padding;
#endif
        }

        protected override void OnSizeAllocated(double width, double height)
        {
            // Before base: insets may have changed (rotation) or only now be available (cold start),
            // and the padding must be in place before the children (the month cells) are laid out.
            ApplySystemBarPadding();

            base.OnSizeAllocated(width, height);

            if (BindingContext is CalendarViewModel vm && height > 0)
            {
                // 70% экрана под карточку, остальное - поля/заголовок/воздух
                vm.NotesOverlayMaxHeight = height * 0.7;
                vm.NotesOverlayListMaxHeight = height * 0.45;
            }
        }

        private void AddToolbarButtons()
        {
            ToolbarItems.Clear();

            var prev = new ToolbarItem
            {
                IconImageSource = "left_arrow.png",
            };
            prev.Clicked += (s, e) =>
            {
                var dt = new DateTime(Vm.Year, Vm.Month, 1).AddMonths(-1);
                Vm.SetMonthYear(dt.Year, dt.Month);
                UpdateDaysHeader();
            };

            var next = new ToolbarItem
            {
                IconImageSource = "right_arrow.png",
            };
            next.Clicked += (s, e) =>
            {
                var dt = new DateTime(Vm.Year, Vm.Month, 1).AddMonths(1);
                Vm.SetMonthYear(dt.Year, dt.Month);
                UpdateDaysHeader();
            };

            ToolbarItems.Add(prev);
            ToolbarItems.Add(next);
        }

        private void UpdateDaysHeader()
        {
            if (Vm == null || DaysHeaderGrid == null)
                return;

            DaysHeaderGrid.Children.Clear();

            var culture = Vm.CurrentCulture;
            var dtf = culture.DateTimeFormat;

            var abbreviated = dtf.AbbreviatedDayNames
                .Select(d => (d.Length > 3 ? d.Substring(0, 3) : d).ToUpper(culture))
                .ToArray();

            // Taking first day of week from settings
            var firstDay = ServiceLocator.Services
                .GetService<DatabaseService>()
                .GetFirstDayOfWeekFromDb();

            var ordered = Enumerable.Range(0, 7)
                .Select(i => abbreviated[((int)firstDay + i) % 7])
                .ToArray();

            for (int i = 0; i < 7; i++)
            {
                // Border around each cell
                var cell = new Border
                {
                    Stroke = Colors.Black,
                    StrokeThickness = 0.5,
                    Padding = 0,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill,
                    Content = new Label
                    {
                        Text = ordered[i],
                        HorizontalOptions = LayoutOptions.Center,
                        VerticalOptions = LayoutOptions.Center,
                        FontAttributes = FontAttributes.Bold,
                        FontSize = 13,
                        TextColor = Colors.Black
                    }
                };

                Grid.SetColumn(cell, i);
                DaysHeaderGrid.Children.Add(cell);
            }
        }

        private async void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Vm is null) return;

            if (e.CurrentSelection == null || e.CurrentSelection.Count == 0)
                return;

            var tapped = e.CurrentSelection[0] as DayItem;
            if (tapped == null)
                return;

            // important: reseting the CollectionView selection so that the next tap on the same element will trigger SelectionChanged again.
            ((CollectionView)sender).SelectedItem = null;

            // if tapped day is already selected, navigate to DayOverview
            if (Vm.SelectedDay != null && Vm.SelectedDay.Date == tapped.Date)
            {
                var navStore = ServiceLocator.Services.GetService<NavigationDataStore>();

                string? windowToken = null;
                if (navStore != null)
                {
                    var daysSnapshot = Vm.Days.ToList();
                    var idx = daysSnapshot.FindIndex(d => d.Date.Date == tapped.Date.Date);
                    if (idx < 0) idx = 0;

                    var window = new DayWindowContext
                    {
                        Days = daysSnapshot,
                        SelectedIndex = idx
                    };

                    windowToken = navStore.Put(window);
                }

                var parameters = new Dictionary<string, object>{{ "Day", tapped }};

                if (!string.IsNullOrWhiteSpace(windowToken))
                    parameters["WindowToken"] = windowToken;

                await Shell.Current.GoToAsync("dayOverview", true, parameters);
                return;
            }

            // orderwise, just select the tapped day
            Vm.SelectedDay = tapped;
        }

        private async void OnMonthTitleTapped(object sender, EventArgs e)
        {
            if (Vm is null || _isMonthPopupOpen) return;

            _isMonthPopupOpen = true;
            try
            {
                var popup = new MonthPickerPopup(Vm.CurrentCulture, Vm.Year, Vm.Month);

                var res = await this.ShowPopupAsync<DateTime?>(
                    popup,
                    PopupOptions.Empty,
                    CancellationToken.None);

                if (res.WasDismissedByTappingOutsideOfPopup)
                    return;

                var dt = res.Result;
                if (dt.HasValue)
                    Vm.SetMonthYear(dt.Value.Year, dt.Value.Month);
            }
            finally
            {
                _isMonthPopupOpen = false;
            }
        }

        protected override bool OnBackButtonPressed()
        {
            Dispatcher.Dispatch(async () =>
            {
                var lang = DataCache.Instance.CurrentLanguageCode;
                string L(string nativeEn) => Localization.GetLocalizedText(nativeEn, lang);

                var ok = await DisplayAlert(
                    L("Exit application?"),
                    L("Do you want to exit PADma application?"),
                    L("Yes"),
                    L("No"));

                if (ok)
                    AppCloser.Close();
            });
            return true;
        }

        private void OnNotesTriangleTapped(object sender, EventArgs e)
        {
            if (Vm == null) return;
            if (sender is not BindableObject bo) return;
            if (bo.BindingContext is not DayItem day) return;

            Vm.ShowNotesOverlayForDay(day.Date);
        }

        private void OnNotesOverlayBackdropTapped(object sender, EventArgs e)
        {
            Vm?.HideNotesOverlay();
        }


    }
}
