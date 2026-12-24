using System;
using System.Collections.Generic;

namespace PersonalMoneyManager.Models;

public class Account
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "Cash"; // Cash | Bank | Card | Savings
    public string CurrencyCode { get; set; } = "USD";
    public decimal InitialBalance { get; set; }
    public string ColorHex { get; set; } = "#4F46E5";
    public bool IsArchived { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Currency? Currency { get; set; }
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
