using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Services;

public class RecurringService
{
    public async Task<int> ProcessDueRecurringAsync()
    {
        await using var db = AppDbContext.Create();
        var today = DateTime.Today;
        var dueRules = await db.RecurringTransactions
            .Where(r => r.IsActive && r.NextDueDate <= today)
            .ToListAsync();

        if (dueRules.Count == 0) return 0;

        var currencies = await db.Currencies.ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase);
        var generated = 0;

        foreach (var rule in dueRules)
        {
            var rate = currencies.TryGetValue(rule.CurrencyCode, out var cur) ? cur.RateToBase : 1m;
            while (rule.IsActive && rule.NextDueDate <= today)
            {
                if (rule.EndDate.HasValue && rule.NextDueDate > rule.EndDate.Value)
                {
                    rule.IsActive = false;
                    break;
                }

                db.Transactions.Add(new Transaction
                {
                    Type = rule.Type,
                    Amount = rule.Amount,
                    CurrencyCode = rule.CurrencyCode,
                    ExchangeRateSnapshot = rate,
                    AccountId = rule.AccountId,
                    CategoryId = rule.CategoryId,
                    Date = rule.NextDueDate,
                    Description = $"{rule.Title} (Recurring)",
                    Notes = $"Auto-generated from {rule.Frequency} recurring rule."
                });

                rule.NextDueDate = CalculateNextDueDate(rule.NextDueDate, rule.Frequency);
                generated++;

                if (rule.EndDate.HasValue && rule.NextDueDate > rule.EndDate.Value)
                    rule.IsActive = false;
            }
        }

        await db.SaveChangesAsync();
        return generated;
    }

    public static DateTime CalculateNextDueDate(DateTime current, string frequency) => frequency switch
    {
        "Daily" => current.AddDays(1),
        "Weekly" => current.AddDays(7),
        "Monthly" => current.AddMonths(1),
        "Yearly" => current.AddYears(1),
        _ => current.AddMonths(1)
    };
}
