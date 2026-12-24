using System;

namespace PersonalMoneyManager.Models;

public class AiChatMessage
{
    public int Id { get; set; }
    public string Role { get; set; } = "assistant"; // user | assistant
    public string Content { get; set; } = string.Empty;
    public string? ActionTarget { get; set; } // e.g. "Invoices"
    public string? ActionLabel { get; set; } // e.g. "Open Overdue Invoices ->"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
