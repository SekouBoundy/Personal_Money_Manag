using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Services;

public class CurrencyService
{
    public async Task<List<Currency>> GetAllAsync()
    {
        await using var db = AppDbContext.Create();
        return await db.Currencies.OrderByDescending(c => c.IsBase).ThenBy(c => c.Code).ToListAsync();
    }

    public async Task<Dictionary<string, Currency>> GetMapAsync()
    {
        var list = await GetAllAsync();
        return list.ToDictionary(c => c.Code, c => c, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<Currency> GetBaseCurrencyAsync()
    {
        await using var db = AppDbContext.Create();
        return await db.Currencies.FirstOrDefaultAsync(c => c.IsBase)
               ?? new Currency { Code = "USD", Name = "US Dollar", Symbol = "$", RateToBase = 1m, IsBase = true };
    }

    public static decimal ConvertToBase(decimal amount, string fromCode, IDictionary<string, Currency> map)
    {
        if (map.TryGetValue(fromCode, out var from))
            return amount * from.RateToBase;
        return amount;
    }

    public static decimal Convert(decimal amount, string fromCode, string toCode, IDictionary<string, Currency> map)
    {
        if (string.Equals(fromCode, toCode, StringComparison.OrdinalIgnoreCase))
            return amount;

        var inBase = ConvertToBase(amount, fromCode, map);
        if (map.TryGetValue(toCode, out var to) && to.RateToBase > 0)
            return inBase / to.RateToBase;
        return inBase;
    }

    public async Task SaveCurrencyAsync(Currency currency)
    {
        await using var db = AppDbContext.Create();
        var code = currency.Code.Trim().ToUpperInvariant();
        var existing = await db.Currencies.FindAsync(code);

        if (existing is null)
        {
            db.Currencies.Add(new Currency
            {
                Code = code,
                Name = currency.Name.Trim(),
                Symbol = currency.Symbol.Trim(),
                RateToBase = currency.IsBase ? 1.0m : currency.RateToBase,
                IsBase = currency.IsBase
            });
        }
        else
        {
            existing.Name = currency.Name.Trim();
            existing.Symbol = currency.Symbol.Trim();
            existing.RateToBase = existing.IsBase ? 1.0m : currency.RateToBase;
        }

        await db.SaveChangesAsync();
    }

    public async Task<bool> DeleteCurrencyAsync(string code)
    {
        await using var db = AppDbContext.Create();
        var currency = await db.Currencies.FindAsync(code);
        if (currency is null || currency.IsBase) return false;

        var inUse = await db.Accounts.AnyAsync(a => a.CurrencyCode == code)
                    || await db.Transactions.AnyAsync(t => t.CurrencyCode == code)
                    || await db.Budgets.AnyAsync(b => b.CurrencyCode == code)
                    || await db.SavingsGoals.AnyAsync(g => g.CurrencyCode == code)
                    || await db.Debts.AnyAsync(d => d.CurrencyCode == code);
        if (inUse) return false;

        db.Currencies.Remove(currency);
        await db.SaveChangesAsync();
        return true;
    }
}
