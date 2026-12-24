using System;

namespace PersonalMoneyManager.Models;

public class Transaction
{
    public int Id { get; set; }
    public string Type { get; set; } = "Expense"; // Income | Expense | Transfer
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public decimal ExchangeRateSnapshot { get; set; } = 1.0m;

    public int AccountId { get; set; }
    public int? ToAccountId { get; set; }
    public int? CategoryId { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;
    public string Description { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Account? Account { get; set; }
    public Account? ToAccount { get; set; }
    public Category? Category { get; set; }
    public Currency? Currency { get; set; }
}
