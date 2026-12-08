using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MotoManager.ViewModels;

public partial class BaseViewModel : ObservableObject
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string title = string.Empty;

    protected static bool TryParseFlexibleDecimal(string? raw, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var cleaned = raw.Replace("R$", "", StringComparison.OrdinalIgnoreCase)
            .Replace(" ", "")
            .Replace(".", ",")
            .Trim();

        return decimal.TryParse(cleaned, NumberStyles.Number, PtBr, out value);
    }

    protected static bool TryParseFlexibleDouble(string? raw, out double value)
    {
        value = 0d;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var cleaned = raw.Replace("km", "", StringComparison.OrdinalIgnoreCase)
            .Replace(" ", "")
            .Replace(".", ",")
            .Trim();

        return double.TryParse(cleaned, NumberStyles.Float, PtBr, out value);
    }

    protected static string FormatHours(double totalHours)
    {
        if (totalHours <= 0d) return "0h 00m";
        var span = TimeSpan.FromHours(totalHours);
        return $"{(int)span.TotalHours}h {span.Minutes:D2}m";
    }
}
