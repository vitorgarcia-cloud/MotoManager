using SQLite;

namespace MotoManager.Models;

/// <summary>
/// Representa um turno de trabalho. Turnos que atravessam a meia-noite são contabilizados na StartDate.
/// </summary>
[Table("Shifts")]
public class Shift
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int MotorcycleId { get; set; }

    /// <summary>
    /// Data de início do turno (somente data, meia-noite). Chave de agrupamento diário/período.
    /// </summary>
    [Indexed]
    public DateTime StartDate { get; set; }

    public DateTime StartDateTime { get; set; }

    /// <summary>
    /// Data e hora de encerramento. Nulo enquanto o turno está aberto.
    /// </summary>
    public DateTime? EndDateTime { get; set; }

    public double StartOdometer { get; set; }

    public double EndOdometer { get; set; }

    /// <summary>
    /// Valor bruto faturado no turno (VALOR DO DIA).
    /// </summary>
    public decimal GrossRevenue { get; set; }

    /// <summary>
    /// Custos operacionais avulsos do turno (ex.: alimentação, lavagem, pedágio).
    /// </summary>
    public decimal OtherExpenses { get; set; }

    [Indexed]
    public bool IsOpen { get; set; }
}
