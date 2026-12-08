namespace MotoManager.Models;

/// <summary>
/// Oferta de corrida extraída da tela em tempo real antes de ser aceita.
/// </summary>
public class RideOffer
{
    public string AppSource { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public double PickupDistanceKm { get; set; }
    public double TripDistanceKm { get; set; }
    public int EstimatedMinutes { get; set; }
    public DateTime DetectedAt { get; set; } = DateTime.Now;

    public double TotalDistanceKm => Math.Max(0, PickupDistanceKm) + Math.Max(0, TripDistanceKm);
}
