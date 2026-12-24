using System;

namespace PersonalMoneyManager.Models;

public class RecurringTransaction
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = "Expense"; // Income | Expense
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public int AccountId { get; set; }
    public int CategoryId { get; set; }
    public string Frequency { get; set; } = "Monthly"; // Daily | Weekly | Monthly | Yearly
    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime NextDueDate { get; set; } = DateTime.Today;
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; } = true;

    public Account? Account { get; set; }
    public Category? Category { get; set; }
    public Currency? Currency { get; set; }
}
