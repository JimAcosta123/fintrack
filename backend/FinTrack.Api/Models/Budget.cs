namespace FinTrack.Api.Models;

/// <summary>Limite de gasto mensual para una categoria de gasto. Se aplica a todos los meses.</summary>
public class Budget
{
    public int Id { get; set; }

    /// <summary>Monto maximo que se quiere gastar por mes en la categoria.</summary>
    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }
}

/// <summary>Estado del presupuesto segun el porcentaje gastado.</summary>
public enum BudgetStatus
{
    /// <summary>Menos del 80% usado.</summary>
    Ok = 1,
    /// <summary>Entre 80% y 100%: cerca del limite.</summary>
    Warning = 2,
    /// <summary>Mas del 100%: limite superado.</summary>
    Exceeded = 3,
}
