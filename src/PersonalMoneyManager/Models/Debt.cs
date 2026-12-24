using System;

namespace PersonalMoneyManager.Models;

public class Debt
{
    public int Id { get; set; }
    public string PersonName { get; set; } = string.Empty;
    public string Direction { get; set; } = "OwedByMe"; // OwedByMe | OwedToMe
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public DateTime? DueDate { get; set; }
    public string Notes { get; set; } = string.Empty;
    public bool IsSettled { get; set; }

    public Currency? Currency { get; set; }
}
