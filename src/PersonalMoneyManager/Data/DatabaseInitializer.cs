using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Data;

public static class DatabaseInitializer
{
    /// <summary>
    /// Creates the SQLite database on first launch and seeds currencies, categories,
    /// settings, and realistic demo/mock data for presentation when no accounts exist yet.
    /// </summary>
    public static async Task InitializeAsync()
    {
        await using var db = AppDbContext.Create();
        await db.Database.EnsureCreatedAsync();

        if (!await db.Currencies.AnyAsync())
        {
            db.Currencies.AddRange(
                new Currency { Code = "USD", Name = "US Dollar", Symbol = "$", RateToBase = 1.0m, IsBase = true },
                new Currency { Code = "TRY", Name = "Turkish Lira", Symbol = "₺", RateToBase = 0.028571m, IsBase = false },
                new Currency { Code = "EUR", Name = "Euro", Symbol = "€", RateToBase = 1.08m, IsBase = false }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Categories.AnyAsync())
        {
            var defaults = new List<Category>
            {
                // Income
                new() { Name = "Salary", Type = "Income", ColorHex = "#059669", IsDefault = true },
                new() { Name = "Freelance", Type = "Income", ColorHex = "#4F46E5", IsDefault = true },
                new() { Name = "Gift", Type = "Income", ColorHex = "#8B5CF6", IsDefault = true },
                new() { Name = "Investment", Type = "Income", ColorHex = "#0EA5E9", IsDefault = true },
                new() { Name = "Other Income", Type = "Income", ColorHex = "#14B8A6", IsDefault = true },

                // Expense
                new() { Name = "Rent & Housing", Type = "Expense", ColorHex = "#4F46E5", IsDefault = true },
                new() { Name = "Food & Dining", Type = "Expense", ColorHex = "#059669", IsDefault = true },
                new() { Name = "Transport", Type = "Expense", ColorHex = "#D97706", IsDefault = true },
                new() { Name = "Utilities", Type = "Expense", ColorHex = "#E11D48", IsDefault = true },
                new() { Name = "Entertainment", Type = "Expense", ColorHex = "#0EA5E9", IsDefault = true },
                new() { Name = "Health", Type = "Expense", ColorHex = "#EC4899", IsDefault = true },
                new() { Name = "Shopping", Type = "Expense", ColorHex = "#6366F1", IsDefault = true },
                new() { Name = "Education", Type = "Expense", ColorHex = "#22C55E", IsDefault = true },
                new() { Name = "Subscriptions", Type = "Expense", ColorHex = "#64748B", IsDefault = true },
                new() { Name = "Other Expense", Type = "Expense", ColorHex = "#94A3B8", IsDefault = true }
            };
            db.Categories.AddRange(defaults);
            await db.SaveChangesAsync();
        }

        await EnsureSettingAsync(db, "Theme", "Light");
        await EnsureSettingAsync(db, "BaseCurrency", "USD");
        await EnsureSettingAsync(db, "LockEnabled", "false");
        await db.SaveChangesAsync();

        if (!await db.Accounts.AnyAsync())
        {
            await SeedMockPresentationDataAsync(db);
        }
    }

    private static async Task SeedMockPresentationDataAsync(AppDbContext db)
    {
        var checking = new Account { Name = "Main Checking", Type = "Bank", CurrencyCode = "USD", InitialBalance = 5000m, ColorHex = "#4F46E5" };
        var cash = new Account { Name = "Cash Wallet", Type = "Cash", CurrencyCode = "USD", InitialBalance = 620.50m, ColorHex = "#059669" };
        var trCard = new Account { Name = "TR Bank Card", Type = "Card", CurrencyCode = "TRY", InitialBalance = 43450m, ColorHex = "#D97706" };
        var savings = new Account { Name = "Emergency Savings", Type = "Savings", CurrencyCode = "USD", InitialBalance = 4050m, ColorHex = "#059669" };

        db.Accounts.AddRange(checking, cash, trCard, savings);
        await db.SaveChangesAsync();

        var cats = await db.Categories.ToListAsync();
        int CatId(string name) => cats.First(c => c.Name == name).Id;

        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var txs = new List<Transaction>
        {
            // Current month transactions
            new() { Type = "Income", Amount = 4200m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, CategoryId = CatId("Salary"), Date = monthStart.AddDays(1), Description = "Monthly payroll deposit" },
            new() { Type = "Income", Amount = 1200m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, CategoryId = CatId("Freelance"), Date = monthStart.AddDays(7), Description = "UI design consulting milestone" },
            new() { Type = "Expense", Amount = 1100m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, CategoryId = CatId("Rent & Housing"), Date = monthStart.AddDays(2), Description = "Monthly apartment rent" },
            new() { Type = "Expense", Amount = 1450m, CurrencyCode = "TRY", ExchangeRateSnapshot = 0.028571m, AccountId = trCard.Id, CategoryId = CatId("Food & Dining"), Date = monthStart.AddDays(4), Description = "Weekly groceries & cafe" },
            new() { Type = "Expense", Amount = 302.57m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, CategoryId = CatId("Food & Dining"), Date = monthStart.AddDays(9), Description = "Dining out & coffee" },
            new() { Type = "Expense", Amount = 405m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, CategoryId = CatId("Transport"), Date = monthStart.AddDays(5), Description = "Commute pass & fuel" },
            new() { Type = "Expense", Amount = 348m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, CategoryId = CatId("Utilities"), Date = monthStart.AddDays(6), Description = "Electricity, water & fiber internet" },
            new() { Type = "Expense", Amount = 224m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, CategoryId = CatId("Entertainment"), Date = monthStart.AddDays(8), Description = "Cinema, streaming & games" },
            new() { Type = "Transfer", Amount = 500m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, ToAccountId = savings.Id, Date = monthStart.AddDays(3), Description = "Monthly emergency fund transfer" }
        };

        // Previous 5 months for 6-Month Cashflow bar chart
        decimal[] pastIncomes = { 4700m, 5100m, 4400m, 5250m, 4950m };
        decimal[] pastExpenses = { 3250m, 3550m, 3980m, 3020m, 3180m };
        for (int i = 1; i <= 5; i++)
        {
            var m = monthStart.AddMonths(-i);
            var idx = 5 - i;
            txs.Add(new Transaction { Type = "Income", Amount = pastIncomes[idx], CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, CategoryId = CatId("Salary"), Date = m.AddDays(1), Description = $"Monthly salary ({m:MMM yyyy})" });
            txs.Add(new Transaction { Type = "Expense", Amount = 1100m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, CategoryId = CatId("Rent & Housing"), Date = m.AddDays(2), Description = $"Apartment rent ({m:MMM yyyy})" });
            txs.Add(new Transaction { Type = "Expense", Amount = pastExpenses[idx] - 1100m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = checking.Id, CategoryId = CatId("Food & Dining"), Date = m.AddDays(10), Description = $"Living & dining expenses ({m:MMM yyyy})" });
        }

        db.Transactions.AddRange(txs);

        // Budgets for current month (OK, WARNING, EXCEEDED)
        db.Budgets.AddRange(
            new Budget { CategoryId = CatId("Rent & Housing"), Year = today.Year, Month = today.Month, LimitAmount = 1400m, CurrencyCode = "USD", AlertThresholdPercent = 80 },
            new Budget { CategoryId = CatId("Food & Dining"), Year = today.Year, Month = today.Month, LimitAmount = 400m, CurrencyCode = "USD", AlertThresholdPercent = 80 },
            new Budget { CategoryId = CatId("Entertainment"), Year = today.Year, Month = today.Month, LimitAmount = 200m, CurrencyCode = "USD", AlertThresholdPercent = 80 }
        );

        // Recurring Rules
        var nextMonth = monthStart.AddMonths(1);
        db.RecurringTransactions.AddRange(
            new RecurringTransaction { Title = "Monthly Payroll Deposit", Type = "Income", Amount = 4200m, CurrencyCode = "USD", AccountId = checking.Id, CategoryId = CatId("Salary"), Frequency = "Monthly", StartDate = monthStart, NextDueDate = nextMonth, IsActive = true },
            new RecurringTransaction { Title = "Apartment Rent", Type = "Expense", Amount = 1100m, CurrencyCode = "USD", AccountId = checking.Id, CategoryId = CatId("Rent & Housing"), Frequency = "Monthly", StartDate = monthStart, NextDueDate = nextMonth, IsActive = true },
            new RecurringTransaction { Title = "Fiber Internet", Type = "Expense", Amount = 550m, CurrencyCode = "TRY", AccountId = trCard.Id, CategoryId = CatId("Utilities"), Frequency = "Monthly", StartDate = monthStart, NextDueDate = nextMonth, IsActive = true },
            new RecurringTransaction { Title = "Cloud Storage Annual Plan", Type = "Expense", Amount = 99m, CurrencyCode = "USD", AccountId = checking.Id, CategoryId = CatId("Subscriptions"), Frequency = "Yearly", StartDate = monthStart, NextDueDate = monthStart.AddYears(1), IsActive = false }
        );

        // Savings Goals
        db.SavingsGoals.AddRange(
            new SavingsGoal { Name = "Emergency Fund", TargetAmount = 6000m, CurrentAmount = 4550m, CurrencyCode = "USD", IsCompleted = false },
            new SavingsGoal { Name = "New Laptop", TargetAmount = 1500m, CurrentAmount = 900m, CurrencyCode = "USD", IsCompleted = false }
        );

        // Debts
        db.Debts.AddRange(
            new Debt { PersonName = "Alex M.", Direction = "OwedToMe", TotalAmount = 400m, PaidAmount = 0m, CurrencyCode = "USD", DueDate = today.AddDays(22) },
            new Debt { PersonName = "Credit Card Installment", Direction = "OwedByMe", TotalAmount = 250m, PaidAmount = 0m, CurrencyCode = "USD", DueDate = today.AddDays(4) }
        );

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
