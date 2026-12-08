using SQLite;

namespace MotoManager.Models;

/// <summary>
/// Registro real de abastecimento no posto. Atualiza LastFuelPricePerLiter da moto e compõe o lucro real semanal/mensal.
/// </summary>
[Table("FuelRefills")]
public class FuelRefill
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int MotorcycleId { get; set; }

    [Indexed]
    public DateTime Date { get; set; }

    public decimal TotalPaid { get; set; }

    public decimal PricePerLiter { get; set; }

    public double Liters { get; set; }

    public double? Odometer { get; set; }
}
