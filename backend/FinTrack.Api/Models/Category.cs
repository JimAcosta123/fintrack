namespace FinTrack.Api.Models;

public enum CategoryType
{
    Income = 1,
    Expense = 2
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public CategoryType Type { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }
    public List<Transaction> Transactions { get; set; } = new();

    /// <summary>Limite mensual (solo categorias de gasto); null si no tiene.</summary>
    public Budget? Budget { get; set; }
}
