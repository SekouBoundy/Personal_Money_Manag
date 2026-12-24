using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Data;

public static class DatabaseInitializer
{
    /// <summary>
    /// Creates the SQLite database on first launch and seeds ONLY currencies (USD default + TRY),
    /// default categories, and default settings. No sample accounts or transactions are seeded.
    /// </summary>
    public static async Task InitializeAsync()
    {
        await using var db = AppDbContext.Create();
        await db.Database.EnsureCreatedAsync();

        if (!await db.Currencies.AnyAsync())
        {
            db.Currencies.AddRange(
                new Currency
                {
                    Code = "USD",
                    Name = "US Dollar",
                    Symbol = "$",
                    RateToBase = 1.0m,
                    IsBase = true
                },
                new Currency
                {
                    Code = "TRY",
                    Name = "Turkish Lira",
                    Symbol = "₺",
                    RateToBase = 0.029m, // Editable manually in Currencies view
                    IsBase = false
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Categories.AnyAsync())
        {
            var defaults = new List<Category>
            {
                // Income
                new() { Name = "Salary", Type = "Income", ColorHex = "#10B981", IsDefault = true },
                new() { Name = "Freelance", Type = "Income", ColorHex = "#06B6D4", IsDefault = true },
                new() { Name = "Gift", Type = "Income", ColorHex = "#8B5CF6", IsDefault = true },
                new() { Name = "Investment", Type = "Income", ColorHex = "#3B82F6", IsDefault = true },
                new() { Name = "Other Income", Type = "Income", ColorHex = "#14B8A6", IsDefault = true },

                // Expense
                new() { Name = "Food & Dining", Type = "Expense", ColorHex = "#F97316", IsDefault = true },
                new() { Name = "Rent & Housing", Type = "Expense", ColorHex = "#EF4444", IsDefault = true },
                new() { Name = "Transport", Type = "Expense", ColorHex = "#F59E0B", IsDefault = true },
                new() { Name = "Utilities", Type = "Expense", ColorHex = "#0EA5E9", IsDefault = true },
                new() { Name = "Health", Type = "Expense", ColorHex = "#EC4899", IsDefault = true },
                new() { Name = "Entertainment", Type = "Expense", ColorHex = "#A855F7", IsDefault = true },
                new() { Name = "Shopping", Type = "Expense", ColorHex = "#6366F1", IsDefault = true },
                new() { Name = "Education", Type = "Expense", ColorHex = "#22C55E", IsDefault = true },
                new() { Name = "Subscriptions", Type = "Expense", ColorHex = "#64748B", IsDefault = true },
                new() { Name = "Other Expense", Type = "Expense", ColorHex = "#94A3B8", IsDefault = true }
            };
            db.Categories.AddRange(defaults);
            await db.SaveChangesAsync();
        }

        await EnsureSettingAsync(db, "Theme", "Dark");
        await EnsureSettingAsync(db, "BaseCurrency", "USD");
        await EnsureSettingAsync(db, "LockEnabled", "false");
        await db.SaveChangesAsync();
    }

    private static async Task EnsureSettingAsync(AppDbContext db, string key, string defaultValue)
    {
        if (!await db.Settings.AnyAsync(s => s.Key == key))
        {
            db.Settings.Add(new Setting { Key = key, Value = defaultValue });
        }
    }
}
