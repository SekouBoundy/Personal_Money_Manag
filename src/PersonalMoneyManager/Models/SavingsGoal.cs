using System;

namespace PersonalMoneyManager.Models;

public class SavingsGoal
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; }
    public decimal CurrentAmount { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public DateTime? TargetDate { get; set; }
    public string Notes { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }

    public Currency? Currency { get; set; }
}
