using System.Globalization;
using System.Text.RegularExpressions;

namespace MotoManager.Services.Parsers;

internal static partial class ParsingHelpers
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    [GeneratedRegex(@"R\$\s*(\d{1,4}(?:[.,]\d{1,2})?)", RegexOptions.IgnoreCase)]
    private static partial Regex CurrencyRegex();

    [GeneratedRegex(@"(\d+(?:[.,]\d+)?)\s*km", RegexOptions.IgnoreCase)]
    private static partial Regex KmRegex();

    [GeneratedRegex(@"(\d+(?:[.,]\d+)?)\s*m(?:\b|etros?)", RegexOptions.IgnoreCase)]
    private static partial Regex MetersRegex();

    [GeneratedRegex(@"(?:(\d+)\s*h(?:oras?)?)?\s*(\d{1,3})\s*min", RegexOptions.IgnoreCase)]
    private static partial Regex DurationRegex();

    public static decimal? ExtractFirstCurrency(IEnumerable<string> texts)
    {
        foreach (var text in texts)
        {
            var match = CurrencyRegex().Match(text);
            if (match.Success && TryParsePtBrDecimal(match.Groups[1].Value, out var value) && value > 0m)
            {
                return value;
            }
        }
        return null;
    }

    public static List<double> ExtractDistancesKm(IEnumerable<string> texts)
    {
        var distances = new List<double>();
        foreach (var text in texts)
        {
            foreach (Match match in KmRegex().Matches(text))
            {
                if (TryParsePtBrDouble(match.Groups[1].Value, out var km) && km >= 0d)
                {
                    distances.Add(km);
                }
            }

            foreach (Match match in MetersRegex().Matches(text))
            {
                if (TryParsePtBrDouble(match.Groups[1].Value, out var meters) && meters > 0d)
                {
                    distances.Add(Math.Round(meters / 1000.0, 2));
                }
            }
        }
        return distances;
    }

    public static int ExtractTotalMinutes(IEnumerable<string> texts)
    {
        int totalMinutes = 0;
        var matchedSegments = 0;

        foreach (var text in texts)
        {
            foreach (Match match in DurationRegex().Matches(text))
            {
                var hours = 0;
                if (match.Groups[1].Success && int.TryParse(match.Groups[1].Value, out var h))
                {
                    hours = h;
                }

                if (int.TryParse(match.Groups[2].Value, out var mins))
                {
                    totalMinutes += (hours * 60) + mins;
                    matchedSegments++;
                    if (matchedSegments >= 2)
                    {
                        return totalMinutes;
                    }
                }
            }
        }

        return totalMinutes;
    }

    private static bool TryParsePtBrDecimal(string raw, out decimal result)
    {
        var normalized = raw.Replace(".", ",").Trim();
        return decimal.TryParse(normalized, NumberStyles.Number, PtBr, out result);
    }

    private static bool TryParsePtBrDouble(string raw, out double result)
    {
        var normalized = raw.Replace(".", ",").Trim();
        return double.TryParse(normalized, NumberStyles.Float, PtBr, out result);
    }
}
