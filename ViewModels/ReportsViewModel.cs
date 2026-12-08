using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MotoManager.Data.Repositories;
using MotoManager.Models;
using MotoManager.Services;
using MotoManager.Services.Calculations;
using MotoManager.Views;

namespace MotoManager.ViewModels;

public partial class ReportsViewModel : BaseViewModel,
    IRecipient<ShiftUpdatedMessage>,
    IRecipient<DataChangedMessage>
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private readonly IShiftRepository _shiftRepo;
    private readonly IMotorcycleRepository _motorcycleRepo;
    private readonly ITipRepository _tipRepo;
    private readonly IFuelRepository _fuelRepo;
    private readonly IDailyExpenseRepository _expenseRepo;
    private readonly ShiftCalculatorService _calculator;

    private DateTime _anchorDate = DateTime.Today;

    public ObservableCollection<ShiftDisplayItem> ClosedShifts { get; } = [];

    [ObservableProperty]
    private bool isWeeklyMode = true;

    [ObservableProperty]
    private bool isMonthlyMode;

    [ObservableProperty]
    private string periodLabel = string.Empty;

    [ObservableProperty]
    private decimal netProfit;

    [ObservableProperty]
    private decimal grossRevenue;

    [ObservableProperty]
    private decimal totalTips;

    [ObservableProperty]
    private decimal realFuelCost;

    [ObservableProperty]
    private decimal otherExpenses;

    [ObservableProperty]
    private decimal avgRevenuePerKm;

    [ObservableProperty]
    private decimal avgRevenuePerHour;

    [ObservableProperty]
    private double totalKmDriven;

    [ObservableProperty]
    private string totalWorkedHoursText = "0h 00m";

    [ObservableProperty]
    private int shiftCount;

    public ReportsViewModel(
        IShiftRepository shiftRepo,
        IMotorcycleRepository motorcycleRepo,
        ITipRepository tipRepo,
        IFuelRepository fuelRepo,
        IDailyExpenseRepository expenseRepo,
        ShiftCalculatorService calculator)
    {
        _shiftRepo = shiftRepo;
        _motorcycleRepo = motorcycleRepo;
        _tipRepo = tipRepo;
        _fuelRepo = fuelRepo;
        _expenseRepo = expenseRepo;
        _calculator = calculator;

        Title = "Relatórios";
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
            var (startDate, endDate) = GetCurrentPeriodBounds();
            PeriodLabel = IsWeeklyMode
                ? $"{startDate:dd/MM} — {endDate:dd/MM/yyyy}"
                : startDate.ToString("MMMM yyyy", PtBr).ToUpperInvariant();

            var shifts = await _shiftRepo.GetByDateRangeAsync(startDate, endDate);
            var closed = shifts.Where(s => !s.IsOpen).ToList();
            var tips = await _tipRepo.GetByDateRangeAsync(startDate, endDate);
            var refills = await _fuelRepo.GetByDateRangeAsync(startDate, endDate);
            var expenses = await _expenseRepo.GetByDateRangeAsync(startDate, endDate);
            var motos = (await _motorcycleRepo.GetAllAsync()).ToDictionary(m => m.Id);

            var summary = _calculator.CalculatePeriodReport(startDate, endDate, closed, tips, refills, expenses);

            NetProfit = summary.NetProfit;
            GrossRevenue = summary.GrossRevenue;
            TotalTips = summary.TotalTips;
            RealFuelCost = summary.RealFuelCost;
            OtherExpenses = summary.OtherExpenses;
            AvgRevenuePerKm = summary.AvgRevenuePerKm;
            AvgRevenuePerHour = summary.AvgRevenuePerHour;
            TotalKmDriven = summary.TotalKmDriven;
            TotalWorkedHoursText = FormatHours(summary.TotalWorkedHours);
            ShiftCount = summary.ShiftCount;

            ClosedShifts.Clear();
            foreach (var shift in closed)
            {
                motos.TryGetValue(shift.MotorcycleId, out var moto);
                var metrics = _calculator.CalculateShiftMetrics(shift, moto);

                ClosedShifts.Add(new ShiftDisplayItem
                {
                    ShiftId = shift.Id,
                    StartDate = shift.StartDate,
                    StartDateTime = shift.StartDateTime,
                    EndDateTime = shift.EndDateTime,
                    MotorcycleName = moto?.Name ?? "Moto",
                    KmDriven = metrics.KmDriven,
                    WorkedHours = metrics.WorkedHours,
                    GrossRevenue = shift.GrossRevenue,
                    ProportionalFuelCost = metrics.ProportionalFuelCost,
                    OtherExpenses = shift.OtherExpenses,
                    EstimatedNetProfit = metrics.DailyProfit,
                    RevenuePerKm = metrics.RevenuePerKm,
                    RevenuePerHour = metrics.RevenuePerHour
                });
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SelectWeeklyAsync()
    {
        if (IsWeeklyMode) return;
        IsWeeklyMode = true;
        IsMonthlyMode = false;
        _anchorDate = DateTime.Today;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task SelectMonthlyAsync()
    {
        if (IsMonthlyMode) return;
        IsWeeklyMode = false;
        IsMonthlyMode = true;
        _anchorDate = DateTime.Today;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task PreviousPeriodAsync()
    {
        _anchorDate = IsWeeklyMode ? _anchorDate.AddDays(-7) : _anchorDate.AddMonths(-1);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NextPeriodAsync()
    {
        _anchorDate = IsWeeklyMode ? _anchorDate.AddDays(7) : _anchorDate.AddMonths(1);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task OpenShiftDetailAsync(ShiftDisplayItem? item)
    {
        if (item is null) return;
        await Shell.Current.GoToAsync($"{nameof(ShiftActionPage)}?mode=detail&shiftId={item.ShiftId}");
    }

    private (DateTime Start, DateTime End) GetCurrentPeriodBounds()
    {
        if (IsWeeklyMode)
        {
            // Semana começa na segunda-feira
            var diff = ((int)_anchorDate.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var start = _anchorDate.Date.AddDays(-diff);
            var end = start.AddDays(6);
            return (start, end);
        }

        var monthStart = new DateTime(_anchorDate.Year, _anchorDate.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        return (monthStart, monthEnd);
    }
}
