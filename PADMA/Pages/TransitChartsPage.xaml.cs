using Microsoft.Maui.Layouts;
using PADMA.Core.Analysis;
using PADMA.Core.Enums;
using PADMA.Core.Models;
using PADMA.Core.Services;
using PADMA.Core.Utilities;
using PADMA.UI.Templates;
using System.ComponentModel;

namespace PADMA.Pages
{
    public partial class TransitChartsPage : ConfigBasePage, PADMA.UI.IBusyOverlayHost
    {
        private bool _isBusy;
        public new bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (_isBusy == value) return;
                _isBusy = value;
                OnPropertyChanged(nameof(IsBusy));
            }
        }

        private string _busyText = "Please wait…";
        public string BusyText
        {
            get => _busyText;
            set
            {
                if (_busyText == value) return;
                _busyText = value;
                OnPropertyChanged(nameof(BusyText));
            }
        }

        public async Task RunBusyAsync(string text, Func<Task> action)
        {
            BusyText = text;
            IsBusy = true;

            await Task.Yield(); // give the UI time to show the overlay

            try { await action(); }
            finally { IsBusy = false; }
        }

        private bool _showCurrentTransits = true;
        private bool _maximumTransitDateMessageShown;
        private bool _minimumTransitDateMessageShown;

        private bool _isAspectsExpanded;
        private bool _aspectAllSelected;
        private bool _aspectSunSelected;
        private bool _aspectMoonSelected;
        private bool _aspectMarsSelected;
        private bool _aspectMercurySelected;
        private bool _aspectJupiterSelected;
        private bool _aspectVenusSelected;
        private bool _aspectSaturnSelected;
        private bool _aspectRahuSelected;
        private bool _isUpdatingAspectSelection;

        private bool _isNatalReferenceExpanded;
        private int _selectedNatalReferenceId = 0; // 0 = Lagna

        private bool _isStepUnitExpanded;

        private DatePicker? transitDatePicker;
        private bool _isRebuildingTransitDatePicker;
        private DateTime _currentTransitLocalDateTime = DateTime.Now;
        public DateTime CurrentTransitLocalDateTime
        {
            get => _currentTransitLocalDateTime;
            set
            {
                if (_currentTransitLocalDateTime == value)
                    return;

                _currentTransitLocalDateTime = value;
                OnPropertyChanged(nameof(CurrentTransitLocalDateTime));
                OnPropertyChanged(nameof(CurrentTransitUtcDateTime));
            }
        }

        public DateTime CurrentTransitUtcDateTime => CurrentTransitLocalDateTime.ToUniversalTime();

        private ETransitStepUnit _selectedStepUnit = ETransitStepUnit.Seconds;
        private string _selectedStepUnitText = string.Empty;

        public ETransitStepUnit SelectedStepUnit
        {
            get => _selectedStepUnit;
            set
            {
                if (_selectedStepUnit == value)
                    return;

                _selectedStepUnit = value;
                OnPropertyChanged(nameof(SelectedStepUnit));
            }
        }

        public string SelectedStepUnitText
        {
            get => _selectedStepUnitText;
            set
            {
                if (_selectedStepUnitText == value)
                    return;

                _selectedStepUnitText = value;
                OnPropertyChanged(nameof(SelectedStepUnitText));
            }
        }

        private int _selectedStepValue = 10;
        public int SelectedStepValue
        {
            get => _selectedStepValue;
            set
            {
                var normalized = value <= 0 ? 1 : value;
                if (_selectedStepValue == normalized)
                    return;

                _selectedStepValue = normalized;
                OnPropertyChanged(nameof(SelectedStepValue));
            }
        }

        private int GetParsedStepValue()
        {
            if (int.TryParse(StepValueEntry.Text, out var value) && value > 0)
                return value;

            return GetDefaultStepValue(SelectedStepUnit);
        }

        private sealed class StepUnitOption
        {
            public ETransitStepUnit Unit { get; init; }
            public string LocalizationKey { get; init; } = string.Empty;
        }

        private static int GetDefaultStepValue(ETransitStepUnit stepUnit) =>
        stepUnit switch
        {
            ETransitStepUnit.Seconds => 10,
            ETransitStepUnit.Minutes => 1,
            ETransitStepUnit.Hours => 1,
            ETransitStepUnit.Days => 1,
            ETransitStepUnit.Months => 1,
            ETransitStepUnit.Years => 1,
            _ => 1
        };

        private string GetLocalizedStepUnitText(ETransitStepUnit unit, string lang)
        {
            var key = unit switch
            {
                ETransitStepUnit.Seconds => "Seconds",
                ETransitStepUnit.Minutes => "Minutes",
                ETransitStepUnit.Hours => "Hours",
                ETransitStepUnit.Days => "Days",
                ETransitStepUnit.Months => "Months",
                ETransitStepUnit.Years => "Years",
                _ => "Seconds"
            };

            return Localization.GetLocalizedText(key, lang);
        }

        public TransitChartsPage()
        {
            InitializeComponent();
            RebuildTransitDatePicker();
            BindingContext = this;

            ChartView.SizeChanged += OnChartViewSizeChanged;
            TransitNavamsaChartView.SizeChanged += OnTransitNavamsaChartSizeChanged;
        }

        private void OnChartViewSizeChanged(object? sender, EventArgs e)
        {
            if (ChartView.Width > 0)
            {
                ChartView.HeightRequest = ChartView.Width;
            }
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            ApplyLocalization();
            UpdateTabState();
            UpdateAspectSelectionUi();
            UpdateNatalReferenceUnderline();
            UpdateAspectsUnderline();
            RefreshStepUnitUnderline();
            UpdateStepUnitUi();

            transitDatePicker.Date = CurrentTransitLocalDateTime.Date;
            transitTimePicker.Time = CurrentTransitLocalDateTime.TimeOfDay;

            Dispatcher.Dispatch(UpdateNatalReferenceUnderline);
            Dispatcher.Dispatch(UpdateAspectsUnderline);
            Dispatcher.Dispatch(RefreshStepUnitUnderline);

            LoadSelectedTabContent();
        }

        protected override async void OnCloseClicked(object sender, EventArgs e)
        {
            await CloseToCalendarAsync();
        }

        protected override bool OnBackButtonPressed()
        {
            Dispatcher.Dispatch(async () => await CloseToCalendarAsync());
            return true;
        }

        // The calendar rebuilds its month grid on the UI thread when shown: keep the overlay up meanwhile.
        private async Task CloseToCalendarAsync()
        {
            if (IsBusy)
                return;

            var lang = DataCache.Instance.CurrentLanguageCode;
            await RunBusyAsync(Localization.GetLocalizedText("Please wait…", lang), async () =>
            {
                ResetTransientUiState();
                await Shell.Current.GoToAsync("//main");
                await Task.Yield();
            });
        }

        private void ResetTransientUiState()
        {
            UpdateTabState();

            // reset transit time
            CurrentTransitLocalDateTime = DateTime.Now;
            transitDatePicker.Date = CurrentTransitLocalDateTime.Date;
            transitTimePicker.Time = CurrentTransitLocalDateTime.TimeOfDay;

            // reset step controls
            SelectedStepUnit = ETransitStepUnit.Seconds;
            SelectedStepValue = GetDefaultStepValue(SelectedStepUnit);
            UpdateStepUnitUi();

            // natal reference dropdown
            _isNatalReferenceExpanded = false;
            NatalReferencePanel.IsVisible = false;
            NatalReferenceArrow.Text = "▼";

            // aspects panel
            _isAspectsExpanded = false;
            AspectsPanel.IsVisible = false;
            AspectsExpandIcon.Text = "▼";
            
            // step unit dropdown
            _isStepUnitExpanded = false;
            StepUnitPanel.IsVisible = false;
            StepUnitArrow.Text = "▼";
        }

        private void ApplyLocalization()
        {
            var lang = DataCache.Instance.CurrentLanguageCode;

            Title = Localization.GetLocalizedText("Transit charts", lang);
            CurrentTabLabel.Text = Localization.GetLocalizedText("Current transits", lang);
            NatalTabLabel.Text = Localization.GetLocalizedText("Transits from Natal", lang);
            
            AspectsLabel.Text = Localization.GetLocalizedText("Aspects", lang);
            AspectsUnderline.WidthRequest = Math.Max(38, AspectsLabel.Text.Length * 10);
            
            LabelAspectAll.Text = Localization.GetLocalizedText("All", lang);
            LabelAspectSun.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.SUN)?.Name ?? "Sun";
            LabelAspectMoon.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.MOON)?.Name ?? "Moon";
            LabelAspectMars.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.MARS)?.Name ?? "Mars";
            LabelAspectMercury.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.MERCURY)?.Name ?? "Mercury";
            LabelAspectJupiter.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.JUPITER)?.Name ?? "Jupiter";
            LabelAspectVenus.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.VENUS)?.Name ?? "Venus";
            LabelAspectSaturn.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.SATURN)?.Name ?? "Saturn";
            LabelAspectRahu.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.RAHU)?.Name ?? "Rahu";

            NatalRefLagnaLabel.Text = Localization.GetLocalizedText("Lagna", lang);
            NatalRefSunLabel.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.SUN)?.Name ?? "Sun";
            NatalRefMoonLabel.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.MOON)?.Name ?? "Moon";
            NatalRefMarsLabel.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.MARS)?.Name ?? "Mars";
            NatalRefMercuryLabel.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.MERCURY)?.Name ?? "Mercury";
            NatalRefJupiterLabel.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.JUPITER)?.Name ?? "Jupiter";
            NatalRefVenusLabel.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.VENUS)?.Name ?? "Venus";
            NatalRefSaturnLabel.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.SATURN)?.Name ?? "Saturn";
            NatalRefRahuLabel.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.RAHU)?.Name ?? "Rahu";
            NatalRefKetuLabel.Text = PanchangaHelper.GetPlanetDescEntity((int)EPlanet.KETU)?.Name ?? "Ketu";

            NatalReferenceLabel.Text = GetNatalReferenceDisplayName(_selectedNatalReferenceId);
            Dispatcher.Dispatch(UpdateNatalReferenceUnderline);

            TableLabelDegree.Text = Localization.GetLocalizedText("Degree", lang);
            TableLabelRasi.Text = Localization.GetLocalizedText("Rasi", lang);
            TableLabelNakshatra.Text = Localization.GetLocalizedText("Nakshatra", lang);
            TableLabelPada.Text = Localization.GetLocalizedText("Pada", lang);
            TableLabelNavamsa.Text = Localization.GetLocalizedText("Navamsa", lang);

            StepSecondsOptionLabel.Text = Localization.GetLocalizedText("Seconds", lang);
            StepMinutesOptionLabel.Text = Localization.GetLocalizedText("Minutes", lang);
            StepHoursOptionLabel.Text = Localization.GetLocalizedText("Hours", lang);
            StepDaysOptionLabel.Text = Localization.GetLocalizedText("Days", lang);
            StepMonthsOptionLabel.Text = Localization.GetLocalizedText("Months", lang);
            StepYearsOptionLabel.Text = Localization.GetLocalizedText("Years", lang);

            if (_isNatalReferenceExpanded)
            {
                Dispatcher.Dispatch(PositionNatalReferencePanel);
            }

            SelectedStepUnitText = GetLocalizedStepUnitText(SelectedStepUnit, lang);
            StepUnitLabel.Text = SelectedStepUnitText;
            RefreshStepUnitUnderline();
            UpdateAspectsUnderline();
            UpdateTabSpecificTexts();
            Dispatcher.Dispatch(RebuildTransitDatePicker);
        }

        private void UpdateTabSpecificTexts()
        {
            var lang = DataCache.Instance.CurrentLanguageCode;

            if (_showCurrentTransits)
            {
                LabelPlanetsTransitPositions.Text =
                    Localization.GetLocalizedText("Transit planet positions", lang);

                LabelTransitNavamsa.Text =
                    Localization.GetLocalizedText("Transit Navamsa", lang);
            }
            else
            {
                LabelPlanetsTransitPositions.Text = 
                    Localization.GetLocalizedText("Natal planet positions", lang);

                LabelTransitNavamsa.Text =
                    Localization.GetLocalizedText("Natal Navamsa", lang);
            }
        }

        private void UpdateNatalReferenceState()
        {
            var isEnabled = !_showCurrentTransits;

            NatalReferenceHeader.InputTransparent = !isEnabled;

            NatalReferenceLabel.TextColor = isEnabled ? Colors.Black : Colors.Gray;
            NatalReferenceArrow.TextColor = isEnabled ? Colors.Black : Colors.Gray;
            NatalReferenceUnderline.Color = isEnabled
                ? Color.FromArgb("#C8A23A")
                : Color.FromArgb("#D0D0D0");

            if (!isEnabled)
            {
                _isNatalReferenceExpanded = false;
                NatalReferencePanel.IsVisible = false;
                NatalReferenceArrow.Text = "▼";
            }
        }

        private void ReloadActiveChartOnly()
        {
            if (_showCurrentTransits)
            {
                LoadCurrentTransitChart(CurrentTransitUtcDateTime);
            }
            else
            {
                LoadNatalTransitChartOnly(CurrentTransitUtcDateTime, _selectedNatalReferenceId);
            }
        }

        private void UpdateAspectsUnderline()
        {
            Dispatcher.Dispatch(() =>
            {
                AspectsLabel.Measure(double.PositiveInfinity, double.PositiveInfinity);
                AspectsUnderline.WidthRequest = Math.Max(24, AspectsLabel.DesiredSize.Width);
            });
        }

        private string GetNatalReferenceDisplayName(int id)
        {
            if (id == 0)
                return Localization.GetLocalizedText("Lagna", DataCache.Instance.CurrentLanguageCode);

            return PanchangaHelper.GetPlanetDescEntity(id)?.Name ?? "Lagna";
        }

        private void OnNatalReferenceTapped(object sender, TappedEventArgs e)
        {
            if (_showCurrentTransits)
                return;

            _isNatalReferenceExpanded = !_isNatalReferenceExpanded;

            if (_isNatalReferenceExpanded)
            {
                PositionNatalReferencePanel();
                NatalReferencePanel.IsVisible = true;
            }
            else
            {
                NatalReferencePanel.IsVisible = false;
            }

            NatalReferenceArrow.Text = _isNatalReferenceExpanded ? "▲" : "▼";
        }

        private void SelectNatalReference(int id)
        {
            _selectedNatalReferenceId = id;
            NatalReferenceLabel.Text = GetNatalReferenceDisplayName(id);
            UpdateTabSpecificTexts();

            _isNatalReferenceExpanded = false;
            NatalReferencePanel.IsVisible = false;
            NatalReferenceArrow.Text = "▼";

            if (!_showCurrentTransits)
            {
                LoadNatalTransitChartOnly(CurrentTransitUtcDateTime, _selectedNatalReferenceId);
            }

            RefreshNatalReferenceVisuals();
        }

        private void OnNatalReferenceLagnaTapped(object sender, TappedEventArgs e) => SelectNatalReference((int)EPlanet.LAGNA);
        private void OnNatalReferenceSunTapped(object sender, TappedEventArgs e) => SelectNatalReference((int)EPlanet.SUN);
        private void OnNatalReferenceMoonTapped(object sender, TappedEventArgs e) => SelectNatalReference((int)EPlanet.MOON);
        private void OnNatalReferenceMarsTapped(object sender, TappedEventArgs e) => SelectNatalReference((int)EPlanet.MARS);
        private void OnNatalReferenceMercuryTapped(object sender, TappedEventArgs e) => SelectNatalReference((int)EPlanet.MERCURY);
        private void OnNatalReferenceJupiterTapped(object sender, TappedEventArgs e) => SelectNatalReference((int)EPlanet.JUPITER);
        private void OnNatalReferenceVenusTapped(object sender, TappedEventArgs e) => SelectNatalReference((int)EPlanet.VENUS);
        private void OnNatalReferenceSaturnTapped(object sender, TappedEventArgs e) => SelectNatalReference((int)EPlanet.SATURN);
        private void OnNatalReferenceRahuTapped(object sender, TappedEventArgs e) => SelectNatalReference((int)EPlanet.RAHU);
        private void OnNatalReferenceKetuTapped(object sender, TappedEventArgs e) => SelectNatalReference((int)EPlanet.KETU);

        private void UpdateTabState()
        {
            var selectedText = Colors.Black;
            var unselectedText = Colors.Gray;

            var selectedIndicator = Color.FromArgb("#C8A23A");   // gold-like
            var unselectedIndicator = Color.FromArgb("#D0D0D0"); // light gray

            CurrentTabLabel.TextColor = _showCurrentTransits ? selectedText : unselectedText;
            NatalTabLabel.TextColor = _showCurrentTransits ? unselectedText : selectedText;

            CurrentTabIndicator.Color = _showCurrentTransits ? selectedIndicator : unselectedIndicator;
            NatalTabIndicator.Color = _showCurrentTransits ? unselectedIndicator : selectedIndicator;

            UpdateNatalReferenceState();
        }

        private void OnCurrentTransitsTapped(object sender, TappedEventArgs e)
        {
            if (_showCurrentTransits)
                return;

            _showCurrentTransits = true;
            ApplyLocalization();
            UpdateTabState();
            LoadSelectedTabContent();
            UpdateTabSpecificTexts();
        }

        private void OnNatalTransitsTapped(object sender, TappedEventArgs e)
        {
            if (!_showCurrentTransits)
                return;

            _showCurrentTransits = false;
            ApplyLocalization();
            UpdateTabState();
            LoadSelectedTabContent();
            UpdateTabSpecificTexts();
        }

        private void LoadSelectedTabContent()
        {
            if (_showCurrentTransits)
            {
                LoadCurrentTransitChart(CurrentTransitUtcDateTime);
            }
            else
            {
                LoadNatalTransitChart(CurrentTransitUtcDateTime, _selectedNatalReferenceId);
            }
        }

        private void LoadCurrentTransitChart(DateTime transitUtc)
        {
            Profile? profile = DataCache.Instance.ActiveProfile;
            var ctx = DataCache.Instance.ProfileContextService.Current;
            if (profile == null || ctx == null)
                return;
            
            var nodeMode = DataCache.Instance.GetActiveNodeSetting();

            var pdList = SwissAnalysis.CalculatePlanetPositionsForDate(transitUtc, ctx.LivingLat, ctx.LivingLon, nodeMode);
            var ascendent = SwissService.CalculateAscendantForDate(transitUtc, ctx.LivingLat, ctx.LivingLon, 0, 'O');

            var lagnaZodiacId = SwissUtility.GetZodiacIdFromDegree(ascendent);
            var lagnaNakshatraId = SwissUtility.GetNakshatraIdFromDegree(ascendent);
            var lagnaPadaId = SwissUtility.GetPadaIdFromDegree(ascendent);
            var lagnaPadaNumber = SwissUtility.GetPadaNumberByPadaId(lagnaPadaId);
            var lagnaNavamsaZodiacId = SwissUtility.GetNavamsaByNakshatraAndPada(lagnaNakshatraId, lagnaPadaNumber);

            var swappedZodiacs = TransitBuilderUtility.SwapZodiacs(DataCache.Instance.ZodiacList.ToList(), lagnaZodiacId);
            var selectedAspectPlanets = GetSelectedAspectPlanets();

            var houses = TransitChartDataService.BuildCurrentTransitChartHouses(
                pdList,
                swappedZodiacs,
                selectedAspectPlanets);

            ChartView.SetHouses(houses);
            BuildTransitPlanetTable(pdList, ascendent);

            var navamsaHouses = TransitChartDataService.BuildTransitNavamsaChartHouses(pdList, lagnaNavamsaZodiacId);
            TransitNavamsaChartView.SetHouses(navamsaHouses);
        }

        private void LoadNatalTransitChartOnly(DateTime transitUtc, int natalReference)
        {
            Profile? profile = DataCache.Instance.ActiveProfile;
            var ctx = DataCache.Instance.ProfileContextService.Current;
            if (profile == null || ctx == null)
                return;

            var nodeMode = DataCache.Instance.GetActiveNodeSetting();
            EPlanet rulerPlanet = (EPlanet)natalReference;

            var natalPdList = ctx.BirthPlanetDataList.ToList();
            var natalAscendent = ctx.BirthAscendent;
            var natalLagnaZodiacId = SwissUtility.GetZodiacIdFromDegree(natalAscendent);

            int rulerZodiacId = natalLagnaZodiacId;

            if (natalReference != 0)
            {
                var rulerPlanetData = natalPdList.FirstOrDefault(i => i.PlanetId == (int)rulerPlanet);
                if (rulerPlanetData == null)
                    return;

                rulerZodiacId = rulerPlanetData.ZodiacId;
            }

            var pdList = SwissAnalysis.CalculatePlanetPositionsForDate(
                transitUtc,
                ctx.LivingLat,
                ctx.LivingLon,
                nodeMode);

            var swappedZodiacs = TransitBuilderUtility.SwapZodiacs(
                DataCache.Instance.ZodiacList.ToList(),
                rulerZodiacId);

            var selectedAspectPlanets = GetSelectedAspectPlanets();

            var houses = TransitChartDataService.BuildNatalChartHousesByRuler(
                natalPdList,
                pdList,
                swappedZodiacs,
                selectedAspectPlanets);

            ChartView.SetHouses(houses);
        }

        private void LoadNatalStaticPanels()
        {
            Profile? profile = DataCache.Instance.ActiveProfile;
            var ctx = DataCache.Instance.ProfileContextService.Current;
            if (profile == null || ctx == null)
                return;

            var natalPdList = ctx.BirthPlanetDataList.ToList();
            var natalAscendent = ctx.BirthAscendent;

            var natalLagnaNakshatraId = SwissUtility.GetNakshatraIdFromDegree(natalAscendent);
            var natalLagnaPadaId = ctx.BirthPadaLagnaId;
            var natalLagnaPadaNumber = SwissUtility.GetPadaNumberByPadaId(natalLagnaPadaId);
            var natalLagnaNavamsaZodiacId = SwissUtility.GetNavamsaByNakshatraAndPada(
                natalLagnaNakshatraId,
                natalLagnaPadaNumber);

            BuildTransitPlanetTable(natalPdList, natalAscendent);

            var navamsaHouses = TransitChartDataService.BuildTransitNavamsaChartHouses(
                natalPdList,
                natalLagnaNavamsaZodiacId);

            TransitNavamsaChartView.SetHouses(navamsaHouses);
        }

        private void LoadNatalTransitChart(DateTime transitUtc, int natalReference)
        {
            LoadNatalTransitChartOnly(transitUtc, natalReference);
            LoadNatalStaticPanels();
        }

        private void OnTransitNavamsaChartSizeChanged(object? sender, EventArgs e)
        {
            if (TransitNavamsaChartView.Width > 0)
                TransitNavamsaChartView.HeightRequest = TransitNavamsaChartView.Width;
        }

        private void OnAspectsHeaderTapped(object sender, TappedEventArgs e)
        {
            _isAspectsExpanded = !_isAspectsExpanded;
            AspectsPanel.IsVisible = _isAspectsExpanded;
            AspectsExpandIcon.Text = _isAspectsExpanded ? "▲" : "▼";
        }

        private void UpdateAspectSelectionUi()
        {
            AspectAllCheck.IsVisible = _aspectAllSelected;
            AspectSunCheck.IsVisible = _aspectSunSelected;
            AspectMoonCheck.IsVisible = _aspectMoonSelected;
            AspectMarsCheck.IsVisible = _aspectMarsSelected;
            AspectMercuryCheck.IsVisible = _aspectMercurySelected;
            AspectJupiterCheck.IsVisible = _aspectJupiterSelected;
            AspectVenusCheck.IsVisible = _aspectVenusSelected;
            AspectSaturnCheck.IsVisible = _aspectSaturnSelected;
            AspectRahuCheck.IsVisible = _aspectRahuSelected;
        }

        private void UpdateAspectAllState()
        {
            _aspectAllSelected =
                _aspectSunSelected &&
                _aspectMoonSelected &&
                _aspectMarsSelected &&
                _aspectMercurySelected &&
                _aspectJupiterSelected &&
                _aspectVenusSelected &&
                _aspectSaturnSelected &&
                _aspectRahuSelected;
        }

        private void ToggleAspect(ref bool value)
        {
            value = !value;
        }

        private void OnAspectAllTapped(object sender, TappedEventArgs e)
        {
            if (_isUpdatingAspectSelection)
                return;

            _isUpdatingAspectSelection = true;

            _aspectAllSelected = !_aspectAllSelected;

            _aspectSunSelected = _aspectAllSelected;
            _aspectMoonSelected = _aspectAllSelected;
            _aspectMarsSelected = _aspectAllSelected;
            _aspectMercurySelected = _aspectAllSelected;
            _aspectJupiterSelected = _aspectAllSelected;
            _aspectVenusSelected = _aspectAllSelected;
            _aspectSaturnSelected = _aspectAllSelected;
            _aspectRahuSelected = _aspectAllSelected;

            UpdateAspectSelectionUi();
            _isUpdatingAspectSelection = false;

            ReloadActiveChartOnly();
        }

        private void OnAspectSunTapped(object sender, TappedEventArgs e)
        {
            ToggleAspect(ref _aspectSunSelected);
            UpdateAspectAllState();
            UpdateAspectSelectionUi();
            ReloadActiveChartOnly();
        }

        private void OnAspectMoonTapped(object sender, TappedEventArgs e)
        {
            ToggleAspect(ref _aspectMoonSelected);
            UpdateAspectAllState();
            UpdateAspectSelectionUi();
            ReloadActiveChartOnly();
        }

        private void OnAspectMarsTapped(object sender, TappedEventArgs e)
        {
            ToggleAspect(ref _aspectMarsSelected);
            UpdateAspectAllState();
            UpdateAspectSelectionUi();
            ReloadActiveChartOnly();
        }

        private void OnAspectMercuryTapped(object sender, TappedEventArgs e)
        {
            ToggleAspect(ref _aspectMercurySelected);
            UpdateAspectAllState();
            UpdateAspectSelectionUi();
            ReloadActiveChartOnly();
        }

        private void OnAspectJupiterTapped(object sender, TappedEventArgs e)
        {
            ToggleAspect(ref _aspectJupiterSelected);
            UpdateAspectAllState();
            UpdateAspectSelectionUi();
            ReloadActiveChartOnly();
        }

        private void OnAspectVenusTapped(object sender, TappedEventArgs e)
        {
            ToggleAspect(ref _aspectVenusSelected);
            UpdateAspectAllState();
            UpdateAspectSelectionUi();
            ReloadActiveChartOnly();
        }

        private void OnAspectSaturnTapped(object sender, TappedEventArgs e)
        {
            ToggleAspect(ref _aspectSaturnSelected);
            UpdateAspectAllState();
            UpdateAspectSelectionUi();
            ReloadActiveChartOnly();
        }

        private void OnAspectRahuTapped(object sender, TappedEventArgs e)
        {
            ToggleAspect(ref _aspectRahuSelected);
            UpdateAspectAllState();
            UpdateAspectSelectionUi();
            ReloadActiveChartOnly();
        }

        private List<EPlanet> GetSelectedAspectPlanets()
        {
            var result = new List<EPlanet>();

            if (_aspectAllSelected)
            {
                result.Add(EPlanet.SUN);
                result.Add(EPlanet.MOON);
                result.Add(EPlanet.MARS);
                result.Add(EPlanet.MERCURY);
                result.Add(EPlanet.JUPITER);
                result.Add(EPlanet.VENUS);
                result.Add(EPlanet.SATURN);
                result.Add(EPlanet.RAHU);
                return result;
            }

            if (_aspectSunSelected) result.Add(EPlanet.SUN);
            if (_aspectMoonSelected) result.Add(EPlanet.MOON);
            if (_aspectMarsSelected) result.Add(EPlanet.MARS);
            if (_aspectMercurySelected) result.Add(EPlanet.MERCURY);
            if (_aspectJupiterSelected) result.Add(EPlanet.JUPITER);
            if (_aspectVenusSelected) result.Add(EPlanet.VENUS);
            if (_aspectSaturnSelected) result.Add(EPlanet.SATURN);
            if (_aspectRahuSelected) result.Add(EPlanet.RAHU);

            return result;
        }

        private void ShiftTransitTime(int direction)
        {
            var lang = DataCache.Instance.CurrentLanguageCode;
            SelectedStepValue = GetParsedStepValue();
            StepValueEntry.Text = SelectedStepValue.ToString();

            int value = SelectedStepValue * direction;

            var newTransitLocalDateTime = SelectedStepUnit switch
            {
                ETransitStepUnit.Seconds => CurrentTransitLocalDateTime.AddSeconds(value),
                ETransitStepUnit.Minutes => CurrentTransitLocalDateTime.AddMinutes(value),
                ETransitStepUnit.Hours => CurrentTransitLocalDateTime.AddHours(value),
                ETransitStepUnit.Days => CurrentTransitLocalDateTime.AddDays(value),
                ETransitStepUnit.Months => CurrentTransitLocalDateTime.AddMonths(value),
                ETransitStepUnit.Years => CurrentTransitLocalDateTime.AddYears(value),
                _ => CurrentTransitLocalDateTime
            };

            if (transitDatePicker != null)
            {
                if (newTransitLocalDateTime.Date > transitDatePicker.MaximumDate)
                {
                    if (!_maximumTransitDateMessageShown)
                    {
                        _maximumTransitDateMessageShown = true;

                        DisplayAlert(
                            Localization.GetLocalizedText("Information", lang),
                            Localization.GetLocalizedText("Reached maximum supported date", lang),
                            "OK");
                    }

                    return;
                }

                if (newTransitLocalDateTime.Date < transitDatePicker.MinimumDate)
                {
                    if (!_minimumTransitDateMessageShown)
                    {
                        _minimumTransitDateMessageShown = true;
                        DisplayAlert(
                            Localization.GetLocalizedText("Information", lang),
                            Localization.GetLocalizedText("Reached minimum supported date", lang),
                            "OK");
                    }

                    return;
                }
            }

            _maximumTransitDateMessageShown = false;
            _minimumTransitDateMessageShown = false;

            CurrentTransitLocalDateTime = newTransitLocalDateTime;

            transitDatePicker.Date = CurrentTransitLocalDateTime.Date;
            transitTimePicker.Time = CurrentTransitLocalDateTime.TimeOfDay;

            ReloadActiveChartOnly();
        }

        private void OnStepUnitTapped(object sender, EventArgs e)
        {
            _isStepUnitExpanded = !_isStepUnitExpanded;

            if (_isStepUnitExpanded)
            {
                PositionStepUnitPanel();
                StepUnitPanel.IsVisible = true;
            }
            else
            {
                StepUnitPanel.IsVisible = false;
            }

            StepUnitArrow.Text = _isStepUnitExpanded ? "▲" : "▼";
        }

        private void OnStepBackClicked(object sender, EventArgs e)
        {
            ShiftTransitTime(-1);
        }

        private void OnStepForwardClicked(object sender, EventArgs e)
        {
            ShiftTransitTime(1);
        }

        // Back to the current moment (same as "⟲" in the desktop app).
        private void OnTransitNowClicked(object sender, EventArgs e)
        {
            var now = DateTime.Now;

            _maximumTransitDateMessageShown = false;
            _minimumTransitDateMessageShown = false;

            // whole seconds, as shown by the time picker
            CurrentTransitLocalDateTime = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second);

            transitDatePicker.Date = CurrentTransitLocalDateTime.Date;
            transitTimePicker.Time = CurrentTransitLocalDateTime.TimeOfDay;

            ReloadActiveChartOnly();
        }

        private void OnTransitDateSelected(object sender, DateChangedEventArgs e)
        {
            if (_isRebuildingTransitDatePicker)
                return;

            if (e.NewDate is not DateTime newDate)
                return;

            CurrentTransitLocalDateTime = new DateTime(
                newDate.Year,
                newDate.Month,
                newDate.Day,
                CurrentTransitLocalDateTime.Hour,
                CurrentTransitLocalDateTime.Minute,
                CurrentTransitLocalDateTime.Second);

            ReloadActiveChartOnly();
        }

        private void OnTransitTimeChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(TimePicker.Time))
                return;

            var time = transitTimePicker.Time ?? TimeSpan.Zero;

            CurrentTransitLocalDateTime = new DateTime(
                CurrentTransitLocalDateTime.Year,
                CurrentTransitLocalDateTime.Month,
                CurrentTransitLocalDateTime.Day,
                time.Hours,
                time.Minutes,
                time.Seconds);

            ReloadActiveChartOnly();
        }

        private void UpdateStepUnitUi()
        {
            var lang = DataCache.Instance.CurrentLanguageCode;

            StepUnitLabel.Text = GetLocalizedStepUnitText(SelectedStepUnit, lang);
            StepUnitArrow.Text = _isStepUnitExpanded ? "▲" : "▼";
            StepValueEntry.Text = SelectedStepValue.ToString();
        }

        private void SetStepUnit(ETransitStepUnit unit)
        {
            SelectedStepUnit = unit;
            SelectedStepValue = GetDefaultStepValue(unit);
            StepValueEntry.Text = SelectedStepValue.ToString();

            var lang = DataCache.Instance.CurrentLanguageCode;
            SelectedStepUnitText = GetLocalizedStepUnitText(unit, lang);
            StepUnitLabel.Text = SelectedStepUnitText;

            _isStepUnitExpanded = false;
            StepUnitPanel.IsVisible = false;
            StepUnitArrow.Text = "▼";

            RefreshStepUnitUnderline();
        }

        private void OnStepSecondsTapped(object sender, TappedEventArgs e) => SetStepUnit(ETransitStepUnit.Seconds);
        private void OnStepMinutesTapped(object sender, TappedEventArgs e) => SetStepUnit(ETransitStepUnit.Minutes);
        private void OnStepHoursTapped(object sender, TappedEventArgs e) => SetStepUnit(ETransitStepUnit.Hours);
        private void OnStepDaysTapped(object sender, TappedEventArgs e) => SetStepUnit(ETransitStepUnit.Days);
        private void OnStepMonthsTapped(object sender, TappedEventArgs e) => SetStepUnit(ETransitStepUnit.Months);
        private void OnStepYearsTapped(object sender, TappedEventArgs e) => SetStepUnit(ETransitStepUnit.Years);

        public sealed class TransitPlanetTableRow
        {
            public string Planet { get; set; } = string.Empty;
            public string Degree { get; set; } = string.Empty;
            public string Zodiac { get; set; } = string.Empty;
            public string Nakshatra { get; set; } = string.Empty;
            public string Pada { get; set; } = string.Empty;
            public string Navamsha { get; set; } = string.Empty;
        }

        public List<TransitPlanetTableRow> TransitPlanetRows { get; set; } = new();

        private void BuildTransitPlanetTable(List<PlanetData> pdList, double ascendant)
        {
            var lang = DataCache.Instance.CurrentLanguageCode;
            var planet = Localization.GetLocalizedText("Lg", lang);
            var lagnaId = SwissUtility.GetZodiacIdFromDegree(ascendant);

            var lagnaZodiacId = SwissUtility.GetZodiacIdFromDegree(ascendant);
            var lagnaNakshatraId = SwissUtility.GetNakshatraIdFromDegree(ascendant);
            var lagnaPadaId = SwissUtility.GetPadaIdFromDegree(ascendant);
            var lagnaPadaNumber = SwissUtility.GetPadaNumberByPadaId(lagnaPadaId);
            var lagnaNavamsaZodiacId = SwissUtility.GetNavamsaByNakshatraAndPada(lagnaNakshatraId, lagnaPadaNumber);

            var lagnaRow = new TransitPlanetTableRow
            {
                Planet = planet,
                Degree = FormatDegree(ascendant),
                Zodiac = GetZodiacDisplay(lagnaZodiacId),
                Nakshatra = GetNakshatraDisplay(lagnaNakshatraId),
                Pada = SwissUtility.GetPadaNumberByPadaId(lagnaPadaId).ToString(),
                Navamsha = GetZodiacDisplay(lagnaNavamsaZodiacId)
            };

            TransitPlanetRows = pdList
                .OrderBy(p => p.PlanetId)
                .Select(p => new TransitPlanetTableRow
                {
                    Planet = GetPlanetShortName(p.PlanetId),
                    Degree = FormatDegree(p.Longitude),
                    Zodiac = GetZodiacDisplay(p.ZodiacId),
                    Nakshatra = GetNakshatraDisplay(p.NakshatraId),
                    Pada = SwissUtility.GetPadaNumberByPadaId(p.PadaId).ToString(),
                    Navamsha = GetZodiacDisplay(p.NavamsaZodiacId) 
                })
                .ToList();

            TransitPlanetRows.Insert(0, lagnaRow);

            TransitPlanetTableView.ItemsSource = null;
            TransitPlanetTableView.ItemsSource = TransitPlanetRows;
        }
        
        private string GetPlanetShortName(int planetId)
        {
            var name = PanchangaHelper.GetPlanetDescEntity(planetId)?.Name ?? planetId.ToString();
            return name.Length >= 2 ? name.Substring(0, 2) : name;
        }

        private string GetZodiacDisplay(int zodiacId)
        {
            return $"{zodiacId}.{ PanchangaHelper.GetZodiacDescEntity(zodiacId).Name}";
        }

        private string GetNakshatraDisplay(int nakshatraId)
        {
            return $"{nakshatraId}.{PanchangaHelper.GetNakshatraDescEntity(nakshatraId).ShortName}";
        }

        private string FormatDegree(double longitude)
        {
            var totalDegrees = longitude % 30.0;
            if (totalDegrees < 0)
                totalDegrees += 30.0;

            int deg = (int)totalDegrees;
            double m1 = (totalDegrees - deg) * 60.0;
            int min = (int)m1;
            int sec = (int)Math.Round((m1 - min) * 60.0);

            if (sec == 60)
            {
                sec = 0;
                min++;
            }

            if (min == 60)
            {
                min = 0;
                deg++;
            }

            return $"{deg}°{min:00}'{sec:00}\"";
        }

        private Point GetAbsolutePositionToRoot(VisualElement element, VisualElement root)
        {
            double x = element.X;
            double y = element.Y;

            Element? parent = element.Parent;
            while (parent is VisualElement ve && parent != root)
            {
                x += ve.X;
                y += ve.Y;
                parent = ve.Parent;
            }

            return new Point(x, y);
        }

        private void PositionStepUnitPanel()
        {
            if (StepUnitHeader == null || CurrentTransitOverlayRoot == null)
                return;

            var p = GetAbsolutePositionToRoot(StepUnitHeader, CurrentTransitOverlayRoot);

            // немного правее начала header и сразу под ним
            double panelX = p.X + 6;
            double panelY = p.Y + StepUnitHeader.Height + 2;

            AbsoluteLayout.SetLayoutBounds(StepUnitPanel, new Rect(panelX, panelY, 110, -1));
            AbsoluteLayout.SetLayoutFlags(StepUnitPanel, AbsoluteLayoutFlags.None);
        }

        private void RefreshStepUnitUnderline()
        {
            Dispatcher.Dispatch(() =>
            {
                StepUnitLabel.Measure(double.PositiveInfinity, double.PositiveInfinity);
                StepUnitline.WidthRequest = StepUnitLabel.DesiredSize.Width;
            });
        }

        private void PositionNatalReferencePanel()
        {
            if (NatalReferenceHeader == null || PageOverlayRoot == null)
                return;

            var p = GetAbsolutePositionToRoot(NatalReferenceHeader, PageOverlayRoot);

            double panelX = p.X;
            double panelY = p.Y + NatalReferenceHeader.Height + 2;

            AbsoluteLayout.SetLayoutBounds(NatalReferencePanel, new Rect(panelX, panelY, 110, -1));
            AbsoluteLayout.SetLayoutFlags(NatalReferencePanel, AbsoluteLayoutFlags.None);
        }

        protected override void OnSizeAllocated(double width, double height)
        {
            base.OnSizeAllocated(width, height);

            if (_isNatalReferenceExpanded)
            {
                RefreshNatalReferenceVisuals();
            }
        }

        private void UpdateNatalReferenceUnderline()
        {
            Dispatcher.Dispatch(() =>
            {
                NatalReferenceUnderline.WidthRequest = NatalReferenceHeader.Width;
                NatalReferenceUnderline.TranslationX = NatalReferenceHeader.X;
            });
        }

        private void RefreshNatalReferenceVisuals()
        {
            Dispatcher.Dispatch(() =>
            {
                UpdateNatalReferenceUnderline();

                if (_isNatalReferenceExpanded)
                    PositionNatalReferencePanel();
            });
        }

        private void RebuildTransitDatePicker()
        {
            if (TransitDatePickerHost == null)
                return;

            _isRebuildingTransitDatePicker = true;

            var currentDate = CurrentTransitLocalDateTime.Date;

            var picker = new DatePicker
            {
                Format = "D",
                Date = currentDate,
                MinimumDate = new DateTime(1900, 1, 1),
                MaximumDate = new DateTime(2100, 12, 31),
                HeightRequest = 38,
                MinimumHeightRequest = 38,
                HorizontalOptions = LayoutOptions.CenterAndExpand,
                VerticalOptions = LayoutOptions.Center,
                BackgroundColor = Colors.Transparent
            };

            picker.DateSelected += OnTransitDateSelected;

            TransitDatePickerHost.Content = picker;

            transitDatePicker = picker;

            _isRebuildingTransitDatePicker = false;
        }


    }
}