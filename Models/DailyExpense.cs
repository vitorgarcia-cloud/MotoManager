using SQLite;

namespace MotoManager.Models;

/// <summary>
/// Despesa operacional avulsa vinculada à data ou a um turno específico.
/// </summary>
[Table("DailyExpenses")]
public class DailyExpense
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int? ShiftId { get; set; }

    [Indexed]
    public DateTime Date { get; set; }

    [MaxLength(120), NotNull]
    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    [MaxLength(40)]
    public string Category { get; set; } = "Operacional";
}
