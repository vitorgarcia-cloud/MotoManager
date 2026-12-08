using MotoManager.Models;

namespace MotoManager.Services.Calculations;

/// <summary>
/// Serviço puro e sem estado com todas as fórmulas financeiras, de turno, combustível e semáforo.
/// </summary>
public class ShiftCalculatorService
{
    /// <summary>
    /// Calcula as horas trabalhadas em decimal usando TimeSpan (ex.: 6h30m = 6.5).
    /// Suporta turnos que atravessam a meia-noite (ex.: 22:00 às 04:30), pois usa DateTime completo.
    /// </summary>
    public double CalculateWorkedHours(DateTime startDateTime, DateTime? endDateTime, DateTime? referenceNow = null)
    {
        var effectiveEnd = endDateTime ?? referenceNow ?? DateTime.Now;
        if (effectiveEnd <= startDateTime)
        {
            return 0d;
        }

        var duration = effectiveEnd - startDateTime;
        return Math.Round(duration.TotalHours, 4);
    }

    /// <summary>
    /// KM-RODADO = KM-FINAL - KM-INICIAL (tratando valores inconsistentes com mínimo 0).
    /// </summary>
    public double CalculateKmDriven(double startOdometer, double endOdometer)
    {
        if (endOdometer <= startOdometer)
        {
            return 0d;
        }

        return Math.Round(endOdometer - startOdometer, 2);
    }

    /// <summary>
    /// R$/KM = Faturamento / KM-RODADO (retorna 0 se KM-RODADO == 0).
    /// </summary>
    public decimal CalculateRevenuePerKm(decimal revenue, double kmDriven)
    {
        if (kmDriven <= 0d)
        {
            return 0m;
        }

        return Math.Round(revenue / (decimal)kmDriven, 2);
    }

    /// <summary>
    /// R$/H = Faturamento / Horas trabalhadas (retorna 0 se horas == 0).
    /// </summary>
    public decimal CalculateRevenuePerHour(decimal revenue, double workedHours)
    {
        if (workedHours <= 0d)
        {
            return 0m;
        }

        return Math.Round(revenue / (decimal)workedHours, 2);
    }

    /// <summary>
    /// Litros Consumidos no Dia = KM-RODADO / AvgKmPerLiter.
    /// </summary>
    public double CalculateProportionalFuelLiters(double kmDriven, double avgKmPerLiter)
    {
        if (kmDriven <= 0d || avgKmPerLiter <= 0d)
        {
            return 0d;
        }

        return Math.Round(kmDriven / avgKmPerLiter, 3);
    }

    /// <summary>
    /// Custo Proporcional de Combustível (R$) = Litros Consumidos * LastFuelPricePerLiter.
    /// </summary>
    public decimal CalculateProportionalFuelCost(double kmDriven, double avgKmPerLiter, decimal lastFuelPricePerLiter)
    {
        if (kmDriven <= 0d || avgKmPerLiter <= 0d || lastFuelPricePerLiter <= 0m)
        {
            return 0m;
        }

        var liters = CalculateProportionalFuelLiters(kmDriven, avgKmPerLiter);
        return Math.Round((decimal)liters * lastFuelPricePerLiter, 2);
    }

    /// <summary>
    /// LUCRO DIA = Faturamento + Gorjetas do Dia - Custo Proporcional de Combustível - Custos Operacionais Avulsos.
    /// </summary>
    public decimal CalculateDailyProfit(
        decimal grossRevenue,
        decimal dailyTips,
        decimal proportionalFuelCost,
        decimal otherExpenses)
    {
        return Math.Round(grossRevenue + dailyTips - proportionalFuelCost - otherExpenses, 2);
    }

    /// <summary>
    /// Calcula todas as métricas de um turno específico (diário proporcional por moto).
    /// </summary>
    public ShiftMetrics CalculateShiftMetrics(
        Shift shift,
        Motorcycle? motorcycle,
        decimal shiftTips = 0m,
        DateTime? referenceNow = null)
    {
        var kmDriven = shift.IsOpen
            ? 0d
            : CalculateKmDriven(shift.StartOdometer, shift.EndOdometer);

        var workedHours = CalculateWorkedHours(shift.StartDateTime, shift.EndDateTime, referenceNow);
        var revPerKm = CalculateRevenuePerKm(shift.GrossRevenue, kmDriven);
        var revPerHour = CalculateRevenuePerHour(shift.GrossRevenue, workedHours);

        var avgKmPerLiter = motorcycle?.AvgKmPerLiter ?? 0d;
        var pricePerLiter = motorcycle?.LastFuelPricePerLiter ?? 0m;

        var liters = CalculateProportionalFuelLiters(kmDriven, avgKmPerLiter);
        var fuelCost = CalculateProportionalFuelCost(kmDriven, avgKmPerLiter, pricePerLiter);
        var dailyProfit = CalculateDailyProfit(shift.GrossRevenue, shiftTips, fuelCost, shift.OtherExpenses);

        return new ShiftMetrics
        {
            KmDriven = kmDriven,
            WorkedHours = workedHours,
            RevenuePerKm = revPerKm,
            RevenuePerHour = revPerHour,
            ProportionalFuelLiters = liters,
            ProportionalFuelCost = fuelCost,
            DailyProfit = dailyProfit
        };
    }

    /// <summary>
    /// Consolida o resumo de um dia específico (agrupado pela StartDate do turno).
    /// </summary>
    public DailyDashboardSummary CalculateDailySummary(
        DateTime date,
        IEnumerable<Shift> dayShifts,
        IReadOnlyDictionary<int, Motorcycle> motorcyclesById,
        IEnumerable<Tip> dayTips,
        IEnumerable<DailyExpense> standaloneExpenses,
        DateTime? referenceNow = null)
    {
        decimal grossRevenue = 0m;
        decimal proportionalFuel = 0m;
        decimal shiftOtherExpenses = 0m;
        double totalKm = 0d;
        double totalHours = 0d;

        foreach (var shift in dayShifts)
        {
            motorcyclesById.TryGetValue(shift.MotorcycleId, out var moto);
            var metrics = CalculateShiftMetrics(shift, moto, 0m, referenceNow);

            grossRevenue += shift.GrossRevenue;
            proportionalFuel += metrics.ProportionalFuelCost;
            shiftOtherExpenses += shift.OtherExpenses;
            totalKm += metrics.KmDriven;
            totalHours += metrics.WorkedHours;
        }

        var totalTips = dayTips.Sum(t => t.Amount);
        var extraExpenses = standaloneExpenses.Where(e => e.ShiftId is null).Sum(e => e.Amount);
        var totalOtherExpenses = shiftOtherExpenses + extraExpenses;

        return new DailyDashboardSummary
        {
            Date = date.Date,
            GrossRevenue = Math.Round(grossRevenue, 2),
            TotalTips = Math.Round(totalTips, 2),
            ProportionalFuelCost = Math.Round(proportionalFuel, 2),
            OtherExpenses = Math.Round(totalOtherExpenses, 2),
            DailyProfit = CalculateDailyProfit(grossRevenue, totalTips, proportionalFuel, totalOtherExpenses),
            TotalKmDriven = Math.Round(totalKm, 2),
            TotalWorkedHours = Math.Round(totalHours, 2),
            RevenuePerKm = CalculateRevenuePerKm(grossRevenue, totalKm),
            RevenuePerHour = CalculateRevenuePerHour(grossRevenue, totalHours)
        };
    }

    /// <summary>
    /// Consolida relatório semanal ou mensal usando o gasto REAL de abastecimento (FuelRefill.TotalPaid).
    /// </summary>
    public PeriodReportSummary CalculatePeriodReport(
        DateTime startDate,
        DateTime endDate,
        IEnumerable<Shift> shifts,
        IEnumerable<Tip> tips,
        IEnumerable<FuelRefill> refills,
        IEnumerable<DailyExpense> standaloneExpenses)
    {
        var shiftList = shifts.ToList();

        decimal grossRevenue = 0m;
        decimal shiftExpenses = 0m;
        double totalKm = 0d;
        double totalHours = 0d;

        foreach (var shift in shiftList)
        {
            grossRevenue += shift.GrossRevenue;
            shiftExpenses += shift.OtherExpenses;
            totalKm += shift.IsOpen ? 0d : CalculateKmDriven(shift.StartOdometer, shift.EndOdometer);
            totalHours += CalculateWorkedHours(shift.StartDateTime, shift.EndDateTime);
        }

        var totalTips = tips.Sum(t => t.Amount);
        var realFuelCost = refills.Sum(r => r.TotalPaid);
        var extraExpenses = standaloneExpenses.Where(e => e.ShiftId is null).Sum(e => e.Amount);
        var totalOtherExpenses = shiftExpenses + extraExpenses;
        var netProfit = grossRevenue + totalTips - realFuelCost - totalOtherExpenses;

        return new PeriodReportSummary
        {
            StartDate = startDate.Date,
            EndDate = endDate.Date,
            GrossRevenue = Math.Round(grossRevenue, 2),
            TotalTips = Math.Round(totalTips, 2),
            RealFuelCost = Math.Round(realFuelCost, 2),
            OtherExpenses = Math.Round(totalOtherExpenses, 2),
            NetProfit = Math.Round(netProfit, 2),
            TotalKmDriven = Math.Round(totalKm, 2),
            TotalWorkedHours = Math.Round(totalHours, 2),
            AvgRevenuePerKm = CalculateRevenuePerKm(grossRevenue, totalKm),
            AvgRevenuePerHour = CalculateRevenuePerHour(grossRevenue, totalHours),
            ShiftCount = shiftList.Count
        };
    }

    /// <summary>
    /// Avalia uma oferta capturada em tempo real pelo Overlay e aplica a lógica do Semáforo Visual.
    /// </summary>
    public RideOfferEvaluation EvaluateRideOffer(RideOffer offer, TrafficLightGoals goals)
    {
        var totalDistance = Math.Round(offer.TotalDistanceKm, 2);
        var revPerKm = CalculateRevenuePerKm(offer.Amount, totalDistance);

        var hours = offer.EstimatedMinutes > 0 ? offer.EstimatedMinutes / 60.0 : 0d;
        var revPerHour = CalculateRevenuePerHour(offer.Amount, hours);

        var status = EvaluateTrafficLight(revPerKm, revPerHour, goals);

        return new RideOfferEvaluation
        {
            Offer = offer,
            TotalDistanceKm = totalDistance,
            RevenuePerKm = revPerKm,
            RevenuePerHour = revPerHour,
            Status = status
        };
    }

    /// <summary>
    /// Verde: ambas as métricas maiores ou iguais à meta ótima (ou R$/KM maior ou igual à ótima quando tempo não informado).
    /// Vermelho: qualquer métrica abaixo da meta mínima.
    /// Amarelo: entre a meta mínima e a meta ótima.
    /// </summary>
    public TrafficLightStatus EvaluateTrafficLight(decimal revenuePerKm, decimal revenuePerHour, TrafficLightGoals goals)
    {
        var hasTimeMetric = revenuePerHour > 0m;

        if (revenuePerKm < goals.MinRevenuePerKm || (hasTimeMetric && revenuePerHour < goals.MinRevenuePerHour))
        {
            return TrafficLightStatus.Red;
        }

        if (revenuePerKm >= goals.IdealRevenuePerKm && (!hasTimeMetric || revenuePerHour >= goals.IdealRevenuePerHour))
        {
            return TrafficLightStatus.Green;
        }

        return TrafficLightStatus.Yellow;
    }
}
