using SQLite;

namespace MotoManager.Models;

/// <summary>
/// Representa um veículo (moto) cadastrado pelo motorista.
/// </summary>
[Table("Motorcycles")]
public class Motorcycle
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(80), NotNull]
    public string Name { get; set; } = string.Empty;

    [MaxLength(16)]
    public string? Plate { get; set; }

    /// <summary>
    /// Consumo médio em quilômetros por litro (km/L).
    /// </summary>
    public double AvgKmPerLiter { get; set; } = 35.0;

    /// <summary>
    /// Último preço pago por litro de combustível (usado como referência no custo proporcional diário).
    /// </summary>
    public decimal LastFuelPricePerLiter { get; set; } = 6.00m;

    /// <summary>
    /// Indica se esta é a moto ativa padrão para novos turnos e monitoramento.
    /// </summary>
    public bool IsActive { get; set; }

    [Ignore]
    public string DisplayName => string.IsNullOrWhiteSpace(Plate) ? Name : $"{Name} ({Plate})";

    /// <summary>
    /// Usado pelos Pickers para exibir o nome da moto.
    /// </summary>
    public override string ToString() => DisplayName;
}
