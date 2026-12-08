namespace MotoManager.Models;

public class ShiftMetrics
{
    public double KmDriven { get; set; }
    public double WorkedHours { get; set; }
    public decimal RevenuePerKm { get; set; }
    public decimal RevenuePerHour { get; set; }
    public double ProportionalFuelLiters { get; set; }
    public decimal ProportionalFuelCost { get; set; }
    public decimal DailyProfit { get; set; }
}

public class DailyDashboardSummary
{
    public DateTime Date { get; set; }
    public decimal GrossRevenue { get; set; }
    public decimal TotalTips { get; set; }
    public decimal ProportionalFuelCost { get; set; }
    public decimal OtherExpenses { get; set; }
    public decimal DailyProfit { get; set; }
    public double TotalKmDriven { get; set; }
    public double TotalWorkedHours { get; set; }
    public decimal RevenuePerKm { get; set; }
    public decimal RevenuePerHour { get; set; }
}

public class DailyFuelConsumptionItem
{
    public DateTime Date { get; set; }
    public string MotorcycleName { get; set; } = string.Empty;
    public double KmDriven { get; set; }
    public double AvgKmPerLiter { get; set; }
    public double EstimatedLiters { get; set; }
    public decimal ReferencePricePerLiter { get; set; }
    public decimal EstimatedCost { get; set; }
}

public class PeriodReportSummary
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal GrossRevenue { get; set; }
    public decimal TotalTips { get; set; }
    public decimal RealFuelCost { get; set; }
    public decimal OtherExpenses { get; set; }
    public decimal NetProfit { get; set; }
    public double TotalKmDriven { get; set; }
    public double TotalWorkedHours { get; set; }
    public decimal AvgRevenuePerKm { get; set; }
    public decimal AvgRevenuePerHour { get; set; }
    public int ShiftCount { get; set; }
}

public class ShiftDisplayItem
{
    public int ShiftId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime StartDateTime { get; set; }
    public DateTime? EndDateTime { get; set; }
    public string MotorcycleName { get; set; } = string.Empty;
    public double KmDriven { get; set; }
    public double WorkedHours { get; set; }
    public decimal GrossRevenue { get; set; }
    public decimal ProportionalFuelCost { get; set; }
    public decimal OtherExpenses { get; set; }
    public decimal EstimatedNetProfit { get; set; }
    public decimal RevenuePerKm { get; set; }
    public decimal RevenuePerHour { get; set; }

    public string TimeRangeText => EndDateTime.HasValue
        ? $"{StartDateTime:HH:mm} → {EndDateTime.Value:HH:mm}"
        : $"{StartDateTime:HH:mm} → Em andamento";

    public string WorkedHoursText
    {
        get
        {
            var span = TimeSpan.FromHours(WorkedHours);
            return $"{(int)span.TotalHours}h {span.Minutes:D2}m";
        }
    }
}
