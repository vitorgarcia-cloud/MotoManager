using MotoManager.Models;

namespace MotoManager.Services.Parsers;

/// <summary>
/// Parser para telas de oferta do app 99 Motorista / Moto (com.taxis99.driver).
/// </summary>
public class NineNineParser : IRideOfferParser
{
    public string PackageName => "com.taxis99.driver";
    public string AppName => "99";

    private static readonly string[] OfferKeywords =
    [
        "aceitar", "99moto", "99pop", "99entrega", "corrida", "km", "min"
    ];

    public RideOffer? Parse(IReadOnlyList<string> screenTexts)
    {
        if (screenTexts.Count == 0) return null;

        var combined = string.Join(" ", screenTexts).ToLowerInvariant();
        if (!OfferKeywords.Any(combined.Contains)) return null;

        var amount = ParsingHelpers.ExtractFirstCurrency(screenTexts);
        var distances = ParsingHelpers.ExtractDistancesKm(screenTexts);

        if (amount is null || amount <= 0m || distances.Count == 0)
        {
            return null;
        }

        double pickupKm = distances.Count >= 2 ? distances[0] : 0d;
        double tripKm = distances.Count >= 2 ? distances[1] : distances[0];
        var minutes = ParsingHelpers.ExtractTotalMinutes(screenTexts);

        return new RideOffer
        {
            AppSource = AppName,
            Amount = amount.Value,
            PickupDistanceKm = pickupKm,
            TripDistanceKm = tripKm,
            EstimatedMinutes = minutes > 0 ? minutes : 10,
            DetectedAt = DateTime.Now
        };
    }
}
