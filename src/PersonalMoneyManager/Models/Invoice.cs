using System;

namespace PersonalMoneyManager.Models;

public class Invoice
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string Direction { get; set; } = "Receivable"; // Receivable | Payable
    public string PartyName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal TaxAmount { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(14);
    public string Status { get; set; } = "Pending"; // Pending | Overdue | Due Soon | Paid
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
