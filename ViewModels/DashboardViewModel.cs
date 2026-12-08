using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MotoManager.Data.Repositories;
using MotoManager.Models;
using MotoManager.Services;
using MotoManager.Services.Calculations;
using MotoManager.Views;

namespace MotoManager.ViewModels;

public partial class DashboardViewModel : BaseViewModel,
    IRecipient<RideCapturedMessage>,
    IRecipient<ShiftUpdatedMessage>,
    IRecipient<DataChangedMessage>
{
    private readonly IMotorcycleRepository _motorcycleRepo;
    private readonly IShiftRepository _shiftRepo;
    private readonly IRideRepository _rideRepo;
    private readonly ITipRepository _tipRepo;
    private readonly IDailyExpenseRepository _expenseRepo;
    private readonly ShiftCalculatorService _calculator;
    private readonly ISettingsService _settings;
    private readonly IPlatformOverlayService _overlayService;

    private bool _suppressMotorcycleChange;
    private bool _suppressMonitoringChange;

    public ObservableCollection<Motorcycle> Motorcycles { get; } = [];

    [ObservableProperty]
    private Motorcycle? selectedMotorcycle;

    [ObservableProperty]
    private bool isMonitoringEnabled;

    [ObservableProperty]
    private bool hasOpenShift;

    [ObservableProperty]
    private Shift? openShift;

    [ObservableProperty]
    private decimal dailyProfit;

    [ObservableProperty]
    private decimal dailyGrossRevenue;

    [ObservableProperty]
    private decimal dailyTips;

    [ObservableProperty]
    private decimal dailyProportionalFuel;

    [ObservableProperty]
    private decimal dailyOtherExpenses;

    [ObservableProperty]
    private decimal revenuePerKm;

    [ObservableProperty]
    private decimal revenuePerHour;

    [ObservableProperty]
    private TrafficLightStatus revenuePerKmStatus = TrafficLightStatus.Yellow;

    [ObservableProperty]
    private TrafficLightStatus revenuePerHourStatus = TrafficLightStatus.Yellow;

    [ObservableProperty]
    private string activeShiftHoursText = "0h 00m";

    [ObservableProperty]
    private double activeShiftStartOdometer;

    [ObservableProperty]
    private decimal activeShiftRevenue;

    [ObservableProperty]
    private int activeShiftRidesCount;

    [ObservableProperty]
    private string activeShiftMotoName = "Nenhuma moto";

    [ObservableProperty]
    private string shiftActionButtonText = "Iniciar Turno";

    [ObservableProperty]
    private string todayHeaderText = DateTime.Today.ToString("dddd, dd/MM", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));

    public DashboardViewModel(
        IMotorcycleRepository motorcycleRepo,
        IShiftRepository shiftRepo,
        IRideRepository rideRepo,
        ITipRepository tipRepo,
        IDailyExpenseRepository expenseRepo,
        ShiftCalculatorService calculator,
        ISettingsService settings,
        IPlatformOverlayService overlayService)
    {
        _motorcycleRepo = motorcycleRepo;
        _shiftRepo = shiftRepo;
        _rideRepo = rideRepo;
        _tipRepo = tipRepo;
        _expenseRepo = expenseRepo;
        _calculator = calculator;
        _settings = settings;
        _overlayService = overlayService;

        Title = "Início";
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    public void Receive(RideCapturedMessage message)
        => MainThread.BeginInvokeOnMainThread(async () => await LoadAsync());

    public void Receive(ShiftUpdatedMessage message)
        => MainThread.BeginInvokeOnMainThread(async () => await LoadAsync());

    public void Receive(DataChangedMessage message)
        => MainThread.BeginInvokeOnMainThread(async () => await LoadAsync());

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var motos = await _motorcycleRepo.GetAllAsync();
            var motoDict = motos.ToDictionary(m => m.Id);

            _suppressMotorcycleChange = true;
            Motorcycles.Clear();
            foreach (var m in motos)
            {
                Motorcycles.Add(m);
            }

            var activeMoto = motos.FirstOrDefault(m => m.IsActive) ?? motos.FirstOrDefault();
            SelectedMotorcycle = activeMoto;
            if (activeMoto is not null)
            {
                _settings.ActiveMotorcycleId = activeMoto.Id;
            }
            _suppressMotorcycleChange = false;

            _suppressMonitoringChange = true;
            IsMonitoringEnabled = _settings.IsMonitoringEnabled;
            _suppressMonitoringChange = false;

            var today = DateTime.Today;
            TodayHeaderText = today.ToString("dddd, dd/MM", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));

            var dayShifts = await _shiftRepo.GetByStartDateAsync(today);
            var dayTips = await _tipRepo.GetByDateAsync(today);
            var dayExpenses = await _expenseRepo.GetByDateAsync(today);

            var summary = _calculator.CalculateDailySummary(today, dayShifts, motoDict, dayTips, dayExpenses);

            DailyProfit = summary.DailyProfit;
            DailyGrossRevenue = summary.GrossRevenue;
            DailyTips = summary.TotalTips;
            DailyProportionalFuel = summary.ProportionalFuelCost;
            DailyOtherExpenses = summary.OtherExpenses;
            RevenuePerKm = summary.RevenuePerKm;
            RevenuePerHour = summary.RevenuePerHour;

            var goals = _settings.GetTrafficLightGoals();
            RevenuePerKmStatus = EvaluateSingleMetric(summary.RevenuePerKm, goals.MinRevenuePerKm, goals.IdealRevenuePerKm);
            RevenuePerHourStatus = EvaluateSingleMetric(summary.RevenuePerHour, goals.MinRevenuePerHour, goals.IdealRevenuePerHour);

            var currentOpen = await _shiftRepo.GetOpenShiftAsync();
            OpenShift = currentOpen;
            HasOpenShift = currentOpen is not null;
            ShiftActionButtonText = HasOpenShift ? "Fechar Turno" : "Iniciar Turno";

            if (currentOpen is not null)
            {
                ActiveShiftStartOdometer = currentOpen.StartOdometer;
                ActiveShiftRevenue = currentOpen.GrossRevenue;
                ActiveShiftHoursText = FormatHours(_calculator.CalculateWorkedHours(currentOpen.StartDateTime, null));
                ActiveShiftMotoName = motoDict.TryGetValue(currentOpen.MotorcycleId, out var shiftMoto)
                    ? shiftMoto.Name
                    : "Moto";

                var rides = await _rideRepo.GetByShiftIdAsync(currentOpen.Id);
                ActiveShiftRidesCount = rides.Count;
            }
            else
            {
                ActiveShiftStartOdometer = 0;
                ActiveShiftRevenue = 0;
                ActiveShiftHoursText = "0h 00m";
                ActiveShiftRidesCount = 0;
                ActiveShiftMotoName = activeMoto?.Name ?? "Nenhuma moto";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedMotorcycleChanged(Motorcycle? value)
    {
        if (_suppressMotorcycleChange || value is null) return;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await _motorcycleRepo.SetActiveAsync(value.Id);
            _settings.ActiveMotorcycleId = value.Id;
            WeakReferenceMessenger.Default.Send(new DataChangedMessage("MotorcycleActive"));
        });
    }

    partial void OnIsMonitoringEnabledChanged(bool value)
    {
        if (_suppressMonitoringChange) return;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (value)
            {
                var hasOverlay = _overlayService.IsOverlayPermissionGranted();
                var hasAccessibility = _overlayService.IsAccessibilityServiceEnabled();

                if (!hasOverlay || !hasAccessibility)
                {
                    _suppressMonitoringChange = true;
                    IsMonitoringEnabled = false;
                    _suppressMonitoringChange = false;
                    _settings.IsMonitoringEnabled = false;

                    var openSettings = await Shell.Current.DisplayAlertAsync(
                        "Permissões Necessárias",
                        "Para ler ofertas na tela e exibir o card flutuante, ative as permissões de Acessibilidade e Sobreposição na aba Ajustes.",
                        "Ir para Ajustes",
                        "Agora não");

                    if (openSettings)
                    {
                        await Shell.Current.GoToAsync("//SettingsPage");
                    }
                    return;
                }

                await _overlayService.RequestNotificationPermissionAsync();
                _settings.IsMonitoringEnabled = true;
                _overlayService.StartMonitoringService();
            }
            else
            {
                _settings.IsMonitoringEnabled = false;
                _overlayService.StopMonitoringService();
            }
        });
    }

    [RelayCommand]
    private async Task OpenShiftActionAsync()
    {
        if (HasOpenShift && OpenShift is not null)
        {
            await Shell.Current.GoToAsync($"{nameof(ShiftActionPage)}?mode=close&shiftId={OpenShift.Id}");
        }
        else
        {
            await Shell.Current.GoToAsync($"{nameof(ShiftActionPage)}?mode=start");
        }
    }

    private static TrafficLightStatus EvaluateSingleMetric(decimal value, decimal min, decimal ideal)
    {
        if (value <= 0m) return TrafficLightStatus.Yellow;
        if (value >= ideal) return TrafficLightStatus.Green;
        if (value >= min) return TrafficLightStatus.Yellow;
        return TrafficLightStatus.Red;
    }
}
