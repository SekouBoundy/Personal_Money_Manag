using System;

namespace PersonalMoneyManager.Models;

public class CompanyProfile
{
    public int Id { get; set; }
    public string Name { get; set; } = "Acme Studio";
    public string BusinessType { get; set; } = "Agency"; // General | Retail | Agency | Freelance | Custom
    public string BaseCurrency { get; set; } = "USD";
    public decimal DefaultTaxRate { get; set; } = 20m;
    public string Email { get; set; } = "founder@acmedesign.co";
    public bool IsOnboarded { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
