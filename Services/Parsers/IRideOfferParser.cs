using MotoManager.Models;

namespace MotoManager.Services.Parsers;

/// <summary>
/// Contrato para extratores de ofertas de corrida por aplicativo.
/// </summary>
public interface IRideOfferParser
{
    string PackageName { get; }
    string AppName { get; }
    RideOffer? Parse(IReadOnlyList<string> screenTexts);
}
