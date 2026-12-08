using MotoManager.Models;

namespace MotoManager.Services.Parsers;

/// <summary>
/// Parser para telas de oferta do app inDrive (sinet.startup.inDriver).
/// </summary>
public class InDriveParser : IRideOfferParser
{
    public string PackageName => "sinet.startup.inDriver";
    public string AppName => "inDrive";

    private static readonly string[] OfferKeywords =
    [
        "aceitar", "oferecer", "indrive", "moto", "km", "min"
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
