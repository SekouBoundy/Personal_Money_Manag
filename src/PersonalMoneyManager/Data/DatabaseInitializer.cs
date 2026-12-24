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
    /// Creates the SQLite database on first launch and seeds Business Money Manager
    /// company profile, adaptive workspace config, Chart of Accounts, invoices, and mock data.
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
                // Revenue (Chart of Accounts)
                new() { Name = "Client Retainers", Type = "Income", ColorHex = "#059669", IsDefault = true },
                new() { Name = "Project Fees", Type = "Income", ColorHex = "#4F46E5", IsDefault = true },
                new() { Name = "Consulting", Type = "Income", ColorHex = "#0EA5E9", IsDefault = true },
                new() { Name = "Product Sales", Type = "Income", ColorHex = "#14B8A6", IsDefault = true },

                // OPEX / COGS (Chart of Accounts)
                new() { Name = "Payroll", Type = "Expense", ColorHex = "#4F46E5", IsDefault = true },
                new() { Name = "Subcontractors", Type = "Expense", ColorHex = "#E11D48", IsDefault = true },
                new() { Name = "SaaS & Hosting", Type = "Expense", ColorHex = "#0EA5E9", IsDefault = true },
                new() { Name = "Office & Rent", Type = "Expense", ColorHex = "#D97706", IsDefault = true },
                new() { Name = "Marketing", Type = "Expense", ColorHex = "#8B5CF6", IsDefault = true },
                new() { Name = "Supplies & COGS", Type = "Expense", ColorHex = "#059669", IsDefault = true },
                new() { Name = "Taxes & Fees", Type = "Expense", ColorHex = "#64748B", IsDefault = true }
            };
            db.Categories.AddRange(defaults);
            await db.SaveChangesAsync();
        }

        await EnsureSettingAsync(db, "Theme", "Light");
        await EnsureSettingAsync(db, "BaseCurrency", "USD");
        await EnsureSettingAsync(db, "LockEnabled", "false");
        await db.SaveChangesAsync();

        if (!await db.CompanyProfiles.AnyAsync())
        {
            var company = new CompanyProfile
            {
                Name = "Acme Studio",
                BusinessType = "Agency",
                BaseCurrency = "USD",
                DefaultTaxRate = 20m,
                Email = "founder@acmedesign.co",
                IsOnboarded = true
            };
            db.CompanyProfiles.Add(company);
            await db.SaveChangesAsync();

            db.WorkspaceConfigs.Add(new WorkspaceConfig
            {
                CompanyId = company.Id,
                ShowInvoicesAR = true,
                ShowVendorBillsAP = true,
                ShowInventoryCogs = false,
                ShowAiAdvisor = true,
                ShowTaxVatCard = true,
                ShowOverdueAlertsCard = true
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Accounts.AnyAsync())
        {
            await SeedMockBusinessDataAsync(db);
        }
    }

    private static async Task SeedMockBusinessDataAsync(AppDbContext db)
    {
        var operating = new Account { Name = "Main Operating Checking", Type = "Bank", CurrencyCode = "USD", InitialBalance = 23170m, ColorHex = "#4F46E5" };
        var payroll = new Account { Name = "Corporate Payroll & Tax", Type = "Bank", CurrencyCode = "USD", InitialBalance = 11200m, ColorHex = "#059669" };
        var reserve = new Account { Name = "Business Reserve", Type = "Savings", CurrencyCode = "USD", InitialBalance = 4600m, ColorHex = "#0EA5E9" };

        db.Accounts.AddRange(operating, payroll, reserve);
        await db.SaveChangesAsync();

        var cats = await db.Categories.ToListAsync();
        int CatId(string name) => cats.First(c => c.Name == name).Id;

        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var txs = new List<Transaction>
        {
            // Current month Business Revenue & OPEX
            new() { Type = "Income", Amount = 12400m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = operating.Id, CategoryId = CatId("Client Retainers"), Date = monthStart.AddDays(1), Description = "Monthly agency retainers (3 clients)" },
            new() { Type = "Income", Amount = 6000m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = operating.Id, CategoryId = CatId("Project Fees"), Date = monthStart.AddDays(8), Description = "Brand & UI redesign milestone" },
            new() { Type = "Expense", Amount = 4800m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = operating.Id, CategoryId = CatId("Payroll"), Date = monthStart.AddDays(2), Description = "Team payroll run" },
            new() { Type = "Expense", Amount = 2150m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = operating.Id, CategoryId = CatId("Subcontractors"), Date = monthStart.AddDays(5), Description = "Frontend & QA contractors" },
            new() { Type = "Expense", Amount = 1120m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = operating.Id, CategoryId = CatId("Office & Rent"), Date = monthStart.AddDays(3), Description = "Studio office lease" },
            new() { Type = "Expense", Amount = 650m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = operating.Id, CategoryId = CatId("SaaS & Hosting"), Date = monthStart.AddDays(6), Description = "CloudHost, Figma & GitHub seats" },
            new() { Type = "Expense", Amount = 400m, CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = operating.Id, CategoryId = CatId("Marketing"), Date = monthStart.AddDays(9), Description = "LinkedIn & portfolio ads" }
        };

        // Previous 5 months for 6-Month Revenue vs OPEX chart
        decimal[] pastRev = { 15800m, 16600m, 15200m, 17500m, 16900m };
        decimal[] pastOpex = { 11400m, 12100m, 12500m, 11200m, 13400m };
        for (int i = 1; i <= 5; i++)
        {
            var m = monthStart.AddMonths(-i);
            var idx = 5 - i;
            txs.Add(new Transaction { Type = "Income", Amount = pastRev[idx], CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = operating.Id, CategoryId = CatId("Client Retainers"), Date = m.AddDays(1), Description = $"Monthly revenue ({m:MMM yyyy})" });
            txs.Add(new Transaction { Type = "Expense", Amount = pastOpex[idx], CurrencyCode = "USD", ExchangeRateSnapshot = 1.0m, AccountId = operating.Id, CategoryId = CatId("Payroll"), Date = m.AddDays(5), Description = $"Operating expenses ({m:MMM yyyy})" });
        }

        db.Transactions.AddRange(txs);

        // Invoices & Payables (A/R & A/P)
        db.Invoices.AddRange(
            new Invoice { InvoiceNumber = "INV-1042", Direction = "Receivable", PartyName = "Northwind Retail Co.", Amount = 2100m, CurrencyCode = "USD", DueDate = today.AddDays(-9), Status = "Overdue" },
            new Invoice { InvoiceNumber = "INV-1045", Direction = "Receivable", PartyName = "Horizon Labs Inc.", Amount = 1100m, CurrencyCode = "USD", DueDate = today.AddDays(-3), Status = "Overdue" },
            new Invoice { InvoiceNumber = "INV-1048", Direction = "Receivable", PartyName = "Apex Media Group", Amount = 3200m, CurrencyCode = "USD", DueDate = today.AddDays(4), Status = "Pending" },
            new Invoice { InvoiceNumber = "BILL-309", Direction = "Payable", PartyName = "CloudHost Infrastructure", Amount = 1850m, CurrencyCode = "USD", DueDate = today.AddDays(6), Status = "Due Soon" }
        );

        // Project Budgets
        db.Budgets.AddRange(
            new Budget { CategoryId = CatId("Payroll"), Year = today.Year, Month = today.Month, LimitAmount = 6000m, CurrencyCode = "USD", AlertThresholdPercent = 80 },
            new Budget { CategoryId = CatId("Subcontractors"), Year = today.Year, Month = today.Month, LimitAmount = 2500m, CurrencyCode = "USD", AlertThresholdPercent = 80 },
            new Budget { CategoryId = CatId("SaaS & Hosting"), Year = today.Year, Month = today.Month, LimitAmount = 500m, CurrencyCode = "USD", AlertThresholdPercent = 80 }
        );

        // Recurring Retainers & Fixed Bills
        var nextMonth = monthStart.AddMonths(1);
        db.RecurringTransactions.AddRange(
            new RecurringTransaction { Title = "Apex Media Retainer", Type = "Income", Amount = 4500m, CurrencyCode = "USD", AccountId = operating.Id, CategoryId = CatId("Client Retainers"), Frequency = "Monthly", StartDate = monthStart, NextDueDate = nextMonth, IsActive = true },
            new RecurringTransaction { Title = "Team Payroll Run", Type = "Expense", Amount = 4800m, CurrencyCode = "USD", AccountId = payroll.Id, CategoryId = CatId("Payroll"), Frequency = "Monthly", StartDate = monthStart, NextDueDate = nextMonth, IsActive = true },
            new RecurringTransaction { Title = "Studio Office Lease", Type = "Expense", Amount = 1120m, CurrencyCode = "USD", AccountId = operating.Id, CategoryId = CatId("Office & Rent"), Frequency = "Monthly", StartDate = monthStart, NextDueDate = nextMonth, IsActive = true }
        );

        // Initial AI Advisor Conversation
        db.AiChatMessages.AddRange(
            new AiChatMessage { Role = "user", Content = "Why did our profit margin dip last month compared to the previous month?" },
            new AiChatMessage
            {
                Role = "assistant",
                Content = "Based on your live ledger:\n• Operating expenses rose to $13,400 last month.\n• 2 client invoices totaling $3,200 (Northwind & Horizon) are still unpaid.\n\nCollecting those 2 overdue invoices will restore your margin above 50%.",
                ActionTarget = "Invoices",
                ActionLabel = "Open Overdue Invoices →"
            }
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
