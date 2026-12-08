using SQLite;

namespace MotoManager.Models;

/// <summary>
/// Gorjeta recebida pelo motorista (Dinheiro, Pix ou App).
/// </summary>
[Table("Tips")]
public class Tip
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int? ShiftId { get; set; }

    [Indexed]
    public DateTime Date { get; set; }

    public decimal Amount { get; set; }

    [MaxLength(20), NotNull]
    public string PaymentMethod { get; set; } = "Pix";

    [MaxLength(200)]
    public string? Notes { get; set; }
}
