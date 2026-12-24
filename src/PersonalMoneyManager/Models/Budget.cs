namespace PersonalMoneyManager.Models;

public class Budget
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal LimitAmount { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public int AlertThresholdPercent { get; set; } = 80;

    public Category? Category { get; set; }
    public Currency? Currency { get; set; }
}
