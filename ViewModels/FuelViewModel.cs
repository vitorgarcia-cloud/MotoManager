using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MotoManager.Data.Repositories;
using MotoManager.Models;
using MotoManager.Services;
using MotoManager.Services.Calculations;

namespace MotoManager.ViewModels;

public partial class FuelViewModel : BaseViewModel,
    IRecipient<ShiftUpdatedMessage>,
    IRecipient<DataChangedMessage>
{
    private readonly IMotorcycleRepository _motorcycleRepo;
    private readonly IShiftRepository _shiftRepo;
    private readonly IFuelRepository _fuelRepo;
    private readonly ShiftCalculatorService _calculator;

    private bool _suppressSelection;

    public ObservableCollection<Motorcycle> Motorcycles { get; } = [];
    public ObservableCollection<DailyFuelConsumptionItem> DailyHistory { get; } = [];
    public ObservableCollection<FuelRefill> RecentRefills { get; } = [];

    [ObservableProperty]
    private Motorcycle? selectedMotorcycle;

    [ObservableProperty]
    private DateTime selectedDate = DateTime.Today;

    [ObservableProperty]
    private decimal dailyFuelCost;

    [ObservableProperty]
    private double dailyKmDriven;

    [ObservableProperty]
    private double dailyEstimatedLiters;

    [ObservableProperty]
    private double selectedMotoAvgKmPerLiter;

    [ObservableProperty]
    private decimal selectedMotoPricePerLiter;

    [ObservableProperty]
    private bool isRefillFormVisible;

    [ObservableProperty]
    private DateTime refillDate = DateTime.Today;

    [ObservableProperty]
    private string refillTotalPaidInput = string.Empty;

    [ObservableProperty]
    private string refillPricePerLiterInput = string.Empty;

    [ObservableProperty]
    private string refillOdometerInput = string.Empty;

    [ObservableProperty]
    private double refillCalculatedLiters;

    public FuelViewModel(
        IMotorcycleRepository motorcycleRepo,
        IShiftRepository shiftRepo,
        IFuelRepository fuelRepo,
        ShiftCalculatorService calculator)
    {
        _motorcycleRepo = motorcycleRepo;
        _shiftRepo = shiftRepo;
        _fuelRepo = fuelRepo;
        _calculator = calculator;

        Title = "Combustível";
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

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
            var previousId = SelectedMotorcycle?.Id;

            _suppressSelection = true;
            Motorcycles.Clear();
            foreach (var moto in motos)
            {
                Motorcycles.Add(moto);
            }

            SelectedMotorcycle = motos.FirstOrDefault(m => m.Id == previousId)
                              ?? motos.FirstOrDefault(m => m.IsActive)
                              ?? motos.FirstOrDefault();
            _suppressSelection = false;

            await RefreshSelectedMotoDataAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedMotorcycleChanged(Motorcycle? value)
    {
        if (_suppressSelection || value is null) return;
        MainThread.BeginInvokeOnMainThread(async () => await RefreshSelectedMotoDataAsync());
    }

    partial void OnSelectedDateChanged(DateTime value)
    {
        if (_suppressSelection) return;
        MainThread.BeginInvokeOnMainThread(async () => await RefreshSelectedMotoDataAsync());
    }

    partial void OnRefillTotalPaidInputChanged(string value) => UpdateCalculatedLiters();
    partial void OnRefillPricePerLiterInputChanged(string value) => UpdateCalculatedLiters();

    private void UpdateCalculatedLiters()
    {
        if (TryParseFlexibleDecimal(RefillTotalPaidInput, out var total)
            && TryParseFlexibleDecimal(RefillPricePerLiterInput, out var price)
            && price > 0m)
        {
            RefillCalculatedLiters = Math.Round((double)(total / price), 2);
        }
        else
        {
            RefillCalculatedLiters = 0d;
        }
    }

    private async Task RefreshSelectedMotoDataAsync()
    {
        if (SelectedMotorcycle is null)
        {
            DailyFuelCost = 0m;
            DailyKmDriven = 0d;
            DailyEstimatedLiters = 0d;
            DailyHistory.Clear();
            RecentRefills.Clear();
            return;
        }

        SelectedMotoAvgKmPerLiter = SelectedMotorcycle.AvgKmPerLiter;
        SelectedMotoPricePerLiter = SelectedMotorcycle.LastFuelPricePerLiter;
        if (string.IsNullOrWhiteSpace(RefillPricePerLiterInput))
        {
            RefillPricePerLiterInput = SelectedMotorcycle.LastFuelPricePerLiter.ToString("F2");
        }

        var dayShifts = await _shiftRepo.GetByMotorcycleAndDateRangeAsync(
            SelectedMotorcycle.Id,
            SelectedDate.Date,
            SelectedDate.Date);

        var dayKm = dayShifts.Where(s => !s.IsOpen)
            .Sum(s => _calculator.CalculateKmDriven(s.StartOdometer, s.EndOdometer));

        DailyKmDriven = Math.Round(dayKm, 2);
        DailyEstimatedLiters = _calculator.CalculateProportionalFuelLiters(dayKm, SelectedMotorcycle.AvgKmPerLiter);
        DailyFuelCost = _calculator.CalculateProportionalFuelCost(
            dayKm,
            SelectedMotorcycle.AvgKmPerLiter,
            SelectedMotorcycle.LastFuelPricePerLiter);

        // Histórico diário dos últimos 14 dias para a moto selecionada
        var rangeStart = DateTime.Today.AddDays(-13);
        var recentShifts = await _shiftRepo.GetByMotorcycleAndDateRangeAsync(
            SelectedMotorcycle.Id,
            rangeStart,
            DateTime.Today);

        DailyHistory.Clear();
        var groupedByDate = recentShifts
            .Where(s => !s.IsOpen)
            .GroupBy(s => s.StartDate.Date)
            .OrderByDescending(g => g.Key);

        foreach (var group in groupedByDate)
        {
            var km = group.Sum(s => _calculator.CalculateKmDriven(s.StartOdometer, s.EndOdometer));
            var liters = _calculator.CalculateProportionalFuelLiters(km, SelectedMotorcycle.AvgKmPerLiter);
            var cost = _calculator.CalculateProportionalFuelCost(
                km,
                SelectedMotorcycle.AvgKmPerLiter,
                SelectedMotorcycle.LastFuelPricePerLiter);

            DailyHistory.Add(new DailyFuelConsumptionItem
            {
                Date = group.Key,
                MotorcycleName = SelectedMotorcycle.Name,
                KmDriven = Math.Round(km, 1),
                AvgKmPerLiter = SelectedMotorcycle.AvgKmPerLiter,
                EstimatedLiters = liters,
                ReferencePricePerLiter = SelectedMotorcycle.LastFuelPricePerLiter,
                EstimatedCost = cost
            });
        }

        // Lista de abastecimentos reais no posto
        var refills = await _fuelRepo.GetByMotorcycleAsync(SelectedMotorcycle.Id);
        RecentRefills.Clear();
        foreach (var refill in refills.Take(20))
        {
            RecentRefills.Add(refill);
        }
    }

    [RelayCommand]
    private void ToggleRefillForm()
    {
        IsRefillFormVisible = !IsRefillFormVisible;
        if (IsRefillFormVisible && SelectedMotorcycle is not null)
        {
            RefillDate = DateTime.Today;
            RefillPricePerLiterInput = SelectedMotorcycle.LastFuelPricePerLiter.ToString("F2");
            RefillTotalPaidInput = string.Empty;
            RefillOdometerInput = string.Empty;
        }
    }

    [RelayCommand]
    private async Task SaveRefillAsync()
    {
        if (SelectedMotorcycle is null)
        {
            await Shell.Current.DisplayAlertAsync("Atenção", "Selecione uma moto.", "OK");
            return;
        }

        if (!TryParseFlexibleDecimal(RefillTotalPaidInput, out var totalPaid) || totalPaid <= 0m)
        {
            await Shell.Current.DisplayAlertAsync("Valor Inválido", "Informe o valor total pago no posto.", "OK");
            return;
        }

        if (!TryParseFlexibleDecimal(RefillPricePerLiterInput, out var pricePerLiter) || pricePerLiter <= 0m)
        {
            await Shell.Current.DisplayAlertAsync("Preço/L Inválido", "Informe o preço por litro pago.", "OK");
            return;
        }

        double? odometer = null;
        if (TryParseFlexibleDouble(RefillOdometerInput, out var parsedOdo) && parsedOdo > 0d)
        {
            odometer = parsedOdo;
        }

        var refill = new FuelRefill
        {
            MotorcycleId = SelectedMotorcycle.Id,
            Date = RefillDate.Date,
            TotalPaid = totalPaid,
            PricePerLiter = pricePerLiter,
            Liters = Math.Round((double)(totalPaid / pricePerLiter), 2),
            Odometer = odometer
        };

        await _fuelRepo.SaveAsync(refill);
        await _motorcycleRepo.UpdateLastFuelPriceAsync(SelectedMotorcycle.Id, pricePerLiter);
        SelectedMotorcycle.LastFuelPricePerLiter = pricePerLiter;

        IsRefillFormVisible = false;
        RefillTotalPaidInput = string.Empty;
        RefillOdometerInput = string.Empty;

        WeakReferenceMessenger.Default.Send(new DataChangedMessage("FuelRefillSaved"));
        await RefreshSelectedMotoDataAsync();
    }

    [RelayCommand]
    private async Task DeleteRefillAsync(FuelRefill? refill)
    {
        if (refill is null) return;

        var confirm = await Shell.Current.DisplayAlertAsync(
            "Excluir Abastecimento",
            $"Remover abastecimento de {refill.TotalPaid:C2} em {refill.Date:dd/MM/yyyy}?",
            "Excluir",
            "Cancelar");

        if (!confirm) return;

        await _fuelRepo.DeleteAsync(refill);
        WeakReferenceMessenger.Default.Send(new DataChangedMessage("FuelRefillDeleted"));
        await RefreshSelectedMotoDataAsync();
    }
}
