using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Services;

public record CurrencyPreset(string Code, string Name, string Symbol, string Flag, decimal FallbackPerUsd)
{
    public string Display => $"{Flag} {Code} — {Name}";
}

public class CurrencyService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public static readonly List<CurrencyPreset> AvailablePresets = new()
    {
        new("GBP", "British Pound", "£", "🇬🇧", 0.7890m),
        new("CAD", "Canadian Dollar", "CA$", "🇨🇦", 1.3850m),
        new("JPY", "Japanese Yen", "¥", "🇯🇵", 154.20m),
        new("AUD", "Australian Dollar", "A$", "🇦🇺", 1.5320m),
        new("CHF", "Swiss Franc", "CHF", "🇨🇭", 0.8820m),
        new("SAR", "Saudi Riyal", "﷼", "🇸🇦", 3.7500m),
        new("AED", "UAE Dirham", "د.إ", "🇦🇪", 3.6725m),
        new("CNY", "Chinese Yuan", "¥", "🇨🇳", 7.2400m)
    };

    public DateTime? LastSyncedAt { get; private set; }
    public bool IsApiConnected { get; private set; }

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

    public async Task<(bool Connected, int UpdatedCount)> SyncLiveRatesAsync()
    {
        var liveRates = await FetchLiveRatesPerUsdAsync();
        if (liveRates is null)
        {
            IsApiConnected = false;
            return (false, 0);
        }

        await using var db = AppDbContext.Create();
        var tracked = await db.Currencies.ToListAsync();
        int updated = 0;

        foreach (var c in tracked)
        {
            if (c.IsBase)
            {
                c.RateToBase = 1.0m;
                continue;
            }
            if (liveRates.TryGetValue(c.Code, out var unitsPerUsd) && unitsPerUsd > 0)
            {
                c.RateToBase = Math.Round(1.0m / unitsPerUsd, 6);
                updated++;
            }
        }

        await db.SaveChangesAsync();
        IsApiConnected = true;
        LastSyncedAt = DateTime.Now;
        return (true, updated);
    }

    public async Task<bool> TrackPresetAsync(CurrencyPreset preset)
    {
        await using var db = AppDbContext.Create();
        if (await db.Currencies.FindAsync(preset.Code) is not null)
            return false;

        var liveRates = await FetchLiveRatesPerUsdAsync();
        decimal perUsd = preset.FallbackPerUsd;
        if (liveRates is not null && liveRates.TryGetValue(preset.Code, out var live) && live > 0)
        {
            perUsd = live;
            IsApiConnected = true;
            LastSyncedAt = DateTime.Now;
        }

        db.Currencies.Add(new Currency
        {
            Code = preset.Code,
            Name = preset.Name,
            Symbol = preset.Symbol,
            RateToBase = Math.Round(1.0m / perUsd, 6),
            IsBase = false
        });
        await db.SaveChangesAsync();
        return true;
    }

    private static async Task<Dictionary<string, decimal>?> FetchLiveRatesPerUsdAsync()
    {
        try
        {
            var json = await Http.GetStringAsync("https://open.er-api.com/v6/latest/USD");
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("rates", out var ratesElem))
                return null;

            var dict = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in ratesElem.EnumerateObject())
            {
                if (prop.Value.TryGetDecimal(out var val))
                    dict[prop.Name] = val;
            }
            return dict;
        }
        catch
        {
            return null;
        }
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
