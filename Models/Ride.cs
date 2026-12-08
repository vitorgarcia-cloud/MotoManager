using SQLite;

namespace MotoManager.Models;

/// <summary>
/// Corrida capturada em tempo real pelo módulo de Acessibilidade + Overlay.
/// </summary>
[Table("Rides")]
public class Ride
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ShiftId { get; set; }

    [MaxLength(30), NotNull]
    public string AppSource { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public double PickupDistanceKm { get; set; }

    public double TripDistanceKm { get; set; }

    public int EstimatedMinutes { get; set; }

    public DateTime CapturedAt { get; set; }

    [Ignore]
    public double TotalDistanceKm => Math.Max(0, PickupDistanceKm) + Math.Max(0, TripDistanceKm);
}
