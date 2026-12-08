using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MotoManager.Data.Repositories;
using MotoManager.Models;
using MotoManager.Services;
using MotoManager.Services.Calculations;

namespace MotoManager.ViewModels;

[QueryProperty(nameof(Mode), "mode")]
[QueryProperty(nameof(ShiftIdParam), "shiftId")]
public partial class ShiftViewModel : BaseViewModel
{
    private readonly IShiftRepository _shiftRepo;
    private readonly IMotorcycleRepository _motorcycleRepo;
    private readonly IRideRepository _rideRepo;
    private readonly ShiftCalculatorService _calculator;

    [ObservableProperty]
    private string mode = "start";

    [ObservableProperty]
    private string shiftIdParam = "0";

    [ObservableProperty]
    private bool isStartMode;

    [ObservableProperty]
    private bool isCloseMode;

    [ObservableProperty]
    private bool isDetailMode;

    public ObservableCollection<Motorcycle> Motorcycles { get; } = [];
    public ObservableCollection<Ride> CapturedRides { get; } = [];

    [ObservableProperty]
    private Motorcycle? selectedMotorcycle;

    [ObservableProperty]
    private string startOdometerInput = string.Empty;

    [ObservableProperty]
    private string endOdometerInput = string.Empty;

    [ObservableProperty]
    private string grossRevenueInput = string.Empty;

    [ObservableProperty]
    private string otherExpensesInput = "0";

    [ObservableProperty]
    private Shift? currentShift;

    [ObservableProperty]
    private string shiftMotoName = string.Empty;

    [ObservableProperty]
    private string shiftTimeInfo = string.Empty;

    [ObservableProperty]
    private double previewKmDriven;

    [ObservableProperty]
    private string previewWorkedHours = "0h 00m";

    [ObservableProperty]
    private decimal previewFuelCost;

    [ObservableProperty]
    private decimal previewNetProfit;

    [ObservableProperty]
    private decimal overlayRidesTotal;

    public ShiftViewModel(
        IShiftRepository shiftRepo,
        IMotorcycleRepository motorcycleRepo,
        IRideRepository rideRepo,
        ShiftCalculatorService calculator)
    {
        _shiftRepo = shiftRepo;
        _motorcycleRepo = motorcycleRepo;
        _rideRepo = rideRepo;
        _calculator = calculator;
    }

    public async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            IsStartMode = string.Equals(Mode, "start", StringComparison.OrdinalIgnoreCase);
            IsCloseMode = string.Equals(Mode, "close", StringComparison.OrdinalIgnoreCase);
            IsDetailMode = string.Equals(Mode, "detail", StringComparison.OrdinalIgnoreCase);

            var motos = await _motorcycleRepo.GetAllAsync();
            Motorcycles.Clear();
            foreach (var m in motos)
            {
                Motorcycles.Add(m);
            }

            if (IsStartMode)
            {
                Title = "Iniciar Turno";
                SelectedMotorcycle = motos.FirstOrDefault(m => m.IsActive) ?? motos.FirstOrDefault();
                StartOdometerInput = string.Empty;
                return;
            }

            int.TryParse(ShiftIdParam, out var shiftId);
            var shift = shiftId > 0
                ? await _shiftRepo.GetByIdAsync(shiftId)
                : await _shiftRepo.GetOpenShiftAsync();

            if (shift is null)
            {
                await Shell.Current.GoToAsync("..");
                return;
            }

            CurrentShift = shift;
            var shiftMoto = motos.FirstOrDefault(m => m.Id == shift.MotorcycleId);
            SelectedMotorcycle = shiftMoto;
            ShiftMotoName = shiftMoto?.DisplayName ?? "Moto";

            var rides = await _rideRepo.GetByShiftIdAsync(shift.Id);
            CapturedRides.Clear();
            foreach (var ride in rides)
            {
                CapturedRides.Add(ride);
            }
            OverlayRidesTotal = rides.Sum(r => r.Amount);

            if (IsCloseMode)
            {
                Title = "Fechar Turno";
                ShiftTimeInfo = $"Iniciado em {shift.StartDateTime:dd/MM HH:mm} • KM Inicial: {shift.StartOdometer:F1}";
                GrossRevenueInput = shift.GrossRevenue > 0m ? shift.GrossRevenue.ToString("F2") : string.Empty;
                OtherExpensesInput = shift.OtherExpenses > 0m ? shift.OtherExpenses.ToString("F2") : "0,00";
                EndOdometerInput = string.Empty;
                RecalculatePreview();
            }
            else if (IsDetailMode)
            {
                Title = $"Turno {shift.StartDate:dd/MM/yyyy}";
                ShiftTimeInfo = $"{shift.StartDateTime:dd/MM HH:mm} → {(shift.EndDateTime?.ToString("dd/MM HH:mm") ?? "Aberto")}";
                var metrics = _calculator.CalculateShiftMetrics(shift, shiftMoto);
                PreviewKmDriven = metrics.KmDriven;
                PreviewWorkedHours = FormatHours(metrics.WorkedHours);
                PreviewFuelCost = metrics.ProportionalFuelCost;
                PreviewNetProfit = metrics.DailyProfit;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnEndOdometerInputChanged(string value) => RecalculatePreview();
    partial void OnGrossRevenueInputChanged(string value) => RecalculatePreview();
    partial void OnOtherExpensesInputChanged(string value) => RecalculatePreview();

    private void RecalculatePreview()
    {
        if (CurrentShift is null) return;

        var endKm = TryParseFlexibleDouble(EndOdometerInput, out var parsedEndKm) ? parsedEndKm : CurrentShift.StartOdometer;
        var revenue = TryParseFlexibleDecimal(GrossRevenueInput, out var parsedRev) ? parsedRev : CurrentShift.GrossRevenue;
        var expenses = TryParseFlexibleDecimal(OtherExpensesInput, out var parsedExp) ? parsedExp : 0m;

        var kmDriven = _calculator.CalculateKmDriven(CurrentShift.StartOdometer, endKm);
        var workedHours = _calculator.CalculateWorkedHours(CurrentShift.StartDateTime, DateTime.Now);
        var fuelCost = _calculator.CalculateProportionalFuelCost(
            kmDriven,
            SelectedMotorcycle?.AvgKmPerLiter ?? 0d,
            SelectedMotorcycle?.LastFuelPricePerLiter ?? 0m);

        PreviewKmDriven = kmDriven;
        PreviewWorkedHours = FormatHours(workedHours);
        PreviewFuelCost = fuelCost;
        PreviewNetProfit = _calculator.CalculateDailyProfit(revenue, 0m, fuelCost, expenses);
    }

    [RelayCommand]
    private async Task ConfirmStartShiftAsync()
    {
        if (SelectedMotorcycle is null)
        {
            await Shell.Current.DisplayAlertAsync("Atenção", "Cadastre ou selecione uma moto antes de iniciar o turno.", "OK");
            return;
        }

        if (!TryParseFlexibleDouble(StartOdometerInput, out var startKm) || startKm < 0d)
        {
            await Shell.Current.DisplayAlertAsync("KM Inicial Inválido", "Informe o odômetro inicial válido (ex.: 15420).", "OK");
            return;
        }

        var existingOpen = await _shiftRepo.GetOpenShiftAsync();
        if (existingOpen is not null)
        {
            await Shell.Current.DisplayAlertAsync("Turno já aberto", "Feche o turno em andamento antes de abrir um novo.", "OK");
            return;
        }

        var now = DateTime.Now;
        var newShift = new Shift
        {
            MotorcycleId = SelectedMotorcycle.Id,
            StartDate = now.Date,
            StartDateTime = now,
            EndDateTime = null,
            StartOdometer = startKm,
            EndOdometer = startKm,
            GrossRevenue = 0m,
            OtherExpenses = 0m,
            IsOpen = true
        };

        await _shiftRepo.SaveAsync(newShift);
        WeakReferenceMessenger.Default.Send(new ShiftUpdatedMessage(newShift.Id));
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task ConfirmCloseShiftAsync()
    {
        if (CurrentShift is null) return;

        if (!TryParseFlexibleDouble(EndOdometerInput, out var endKm) || endKm < CurrentShift.StartOdometer)
        {
            await Shell.Current.DisplayAlertAsync(
                "KM Final Inválido",
                $"O KM final deve ser maior ou igual ao KM inicial ({CurrentShift.StartOdometer:F1}).",
                "OK");
            return;
        }

        if (!TryParseFlexibleDecimal(GrossRevenueInput, out var revenue) || revenue < 0m)
        {
            await Shell.Current.DisplayAlertAsync("Valor Inválido", "Informe o valor total faturado no turno.", "OK");
            return;
        }

        TryParseFlexibleDecimal(OtherExpensesInput, out var expenses);
        if (expenses < 0m) expenses = 0m;

        CurrentShift.EndDateTime = DateTime.Now;
        CurrentShift.EndOdometer = endKm;
        CurrentShift.GrossRevenue = revenue;
        CurrentShift.OtherExpenses = expenses;
        CurrentShift.IsOpen = false;

        await _shiftRepo.SaveAsync(CurrentShift);
        WeakReferenceMessenger.Default.Send(new ShiftUpdatedMessage(CurrentShift.Id));
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
