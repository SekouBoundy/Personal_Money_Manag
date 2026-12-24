using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Services;

public record AccountBalanceDto(Account Account, decimal Balance, decimal BalanceInBase);
public record BudgetProgressDto(Budget Budget, decimal Spent, decimal SpentInBudgetCurrency, double PercentUsed, bool IsWarning, bool IsExceeded);
public record CategorySliceDto(string Name, string ColorHex, decimal AmountInBase, double Percentage);
public record MonthlyCashflowDto(string Label, decimal IncomeInBase, decimal ExpenseInBase);
public record DashboardSummaryDto(
    string BaseCurrencySymbol,
    string BaseCurrencyCode,
    decimal TotalBalance,
    decimal MonthlyIncome,
    decimal MonthlyExpense,
    decimal MonthlyNet,
    decimal TotalSavingsGoalsCurrent,
    decimal TotalSavingsGoalsTarget,
    decimal TotalOwedByMe,
    decimal TotalOwedToMe,
    int ActiveBudgetAlerts);

public class FinanceService
{
    public async Task<List<AccountBalanceDto>> GetAccountsWithBalancesAsync(bool includeArchived = false)
    {
        await using var db = AppDbContext.Create();
        var currencies = await db.Currencies.ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase);

        var accounts = await db.Accounts
            .Include(a => a.Currency)
            .Where(a => includeArchived || !a.IsArchived)
            .OrderBy(a => a.Name)
            .ToListAsync();

        var transactions = await db.Transactions.ToListAsync();
        var result = new List<AccountBalanceDto>();

        foreach (var account in accounts)
        {
            var balance = account.InitialBalance;

            foreach (var tx in transactions)
            {
                var txAmountInAccountCur = CurrencyService.Convert(tx.Amount, tx.CurrencyCode, account.CurrencyCode, currencies);

                if (tx.AccountId == account.Id)
                {
                    if (tx.Type == "Income") balance += txAmountInAccountCur;
                    else if (tx.Type == "Expense" || tx.Type == "Transfer") balance -= txAmountInAccountCur;
                }
                else if (tx.Type == "Transfer" && tx.ToAccountId == account.Id)
                {
                    balance += txAmountInAccountCur;
                }
            }

            var inBase = CurrencyService.ConvertToBase(balance, account.CurrencyCode, currencies);
            result.Add(new AccountBalanceDto(account, Math.Round(balance, 2), Math.Round(inBase, 2)));
        }

        return result;
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(int year, int month)
    {
        await using var db = AppDbContext.Create();
        var currencies = await db.Currencies.ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase);
        var baseCur = currencies.Values.FirstOrDefault(c => c.IsBase)
                      ?? new Currency { Code = "USD", Symbol = "$", RateToBase = 1m, IsBase = true };

        var accounts = await GetAccountsWithBalancesAsync();
        var totalBalance = accounts.Sum(a => a.BalanceInBase);

        var monthTx = await db.Transactions
            .Where(t => t.Date.Year == year && t.Date.Month == month && t.Type != "Transfer")
            .ToListAsync();

        var income = monthTx.Where(t => t.Type == "Income")
            .Sum(t => CurrencyService.ConvertToBase(t.Amount, t.CurrencyCode, currencies));
        var expense = monthTx.Where(t => t.Type == "Expense")
            .Sum(t => CurrencyService.ConvertToBase(t.Amount, t.CurrencyCode, currencies));

        var goals = await db.SavingsGoals.ToListAsync();
        var goalsCurrent = goals.Sum(g => CurrencyService.ConvertToBase(g.CurrentAmount, g.CurrencyCode, currencies));
        var goalsTarget = goals.Sum(g => CurrencyService.ConvertToBase(g.TargetAmount, g.CurrencyCode, currencies));

        var debts = await db.Debts.Where(d => !d.IsSettled).ToListAsync();
        var owedByMe = debts.Where(d => d.Direction == "OwedByMe")
            .Sum(d => CurrencyService.ConvertToBase(Math.Max(0, d.TotalAmount - d.PaidAmount), d.CurrencyCode, currencies));
        var owedToMe = debts.Where(d => d.Direction == "OwedToMe")
            .Sum(d => CurrencyService.ConvertToBase(Math.Max(0, d.TotalAmount - d.PaidAmount), d.CurrencyCode, currencies));

        var budgets = await GetBudgetProgressAsync(year, month);
        var alerts = budgets.Count(b => b.IsWarning || b.IsExceeded);

        return new DashboardSummaryDto(
            baseCur.Symbol,
            baseCur.Code,
            Math.Round(totalBalance, 2),
            Math.Round(income, 2),
            Math.Round(expense, 2),
            Math.Round(income - expense, 2),
            Math.Round(goalsCurrent, 2),
            Math.Round(goalsTarget, 2),
            Math.Round(owedByMe, 2),
            Math.Round(owedToMe, 2),
            alerts);
    }

    public async Task<List<BudgetProgressDto>> GetBudgetProgressAsync(int year, int month)
    {
        await using var db = AppDbContext.Create();
        var currencies = await db.Currencies.ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase);

        var budgets = await db.Budgets
            .Include(b => b.Category)
            .Include(b => b.Currency)
            .Where(b => b.Year == year && b.Month == month)
            .ToListAsync();

        var expenses = await db.Transactions
            .Where(t => t.Type == "Expense" && t.Date.Year == year && t.Date.Month == month && t.CategoryId != null)
            .ToListAsync();

        var list = new List<BudgetProgressDto>();
        foreach (var b in budgets)
        {
            var spentInBase = expenses
                .Where(e => e.CategoryId == b.CategoryId)
                .Sum(e => CurrencyService.ConvertToBase(e.Amount, e.CurrencyCode, currencies));

            var spentInBudgetCur = CurrencyService.Convert(spentInBase,
                currencies.Values.FirstOrDefault(c => c.IsBase)?.Code ?? "USD",
                b.CurrencyCode,
                currencies);

            var pct = b.LimitAmount > 0 ? (double)(spentInBudgetCur / b.LimitAmount) * 100.0 : 0.0;
            var isExceeded = pct >= 100.0;
            var isWarning = !isExceeded && pct >= b.AlertThresholdPercent;

            list.Add(new BudgetProgressDto(
                b,
                Math.Round(spentInBase, 2),
                Math.Round(spentInBudgetCur, 2),
                Math.Round(pct, 1),
                isWarning,
                isExceeded));
        }

        return list.OrderByDescending(x => x.PercentUsed).ToList();
    }

    public async Task<List<CategorySliceDto>> GetCategoryBreakdownAsync(int year, int month)
    {
        await using var db = AppDbContext.Create();
        var currencies = await db.Currencies.ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase);

        var expenses = await db.Transactions
            .Include(t => t.Category)
            .Where(t => t.Type == "Expense" && t.Date.Year == year && t.Date.Month == month)
            .ToListAsync();

        var grouped = expenses
            .GroupBy(t => new
            {
                Name = t.Category?.Name ?? "Uncategorized",
                Color = t.Category?.ColorHex ?? "#64748B"
            })
            .Select(g => new
            {
                g.Key.Name,
                g.Key.Color,
                Total = g.Sum(x => CurrencyService.ConvertToBase(x.Amount, x.CurrencyCode, currencies))
            })
            .Where(g => g.Total > 0)
            .OrderByDescending(g => g.Total)
            .ToList();

        var grandTotal = grouped.Sum(g => g.Total);
        if (grandTotal <= 0) return new List<CategorySliceDto>();

        return grouped.Select(g => new CategorySliceDto(
            g.Name,
            g.Color,
            Math.Round(g.Total, 2),
            Math.Round((double)(g.Total / grandTotal) * 100.0, 1)))
            .ToList();
    }

    public async Task<List<MonthlyCashflowDto>> GetMonthlyCashflowAsync(int months = 6)
    {
        await using var db = AppDbContext.Create();
        var currencies = await db.Currencies.ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase);
        var now = DateTime.Today;
        var start = new DateTime(now.Year, now.Month, 1).AddMonths(-(months - 1));

        var txList = await db.Transactions
            .Where(t => t.Date >= start && t.Type != "Transfer")
            .ToListAsync();

        var result = new List<MonthlyCashflowDto>();
        for (int i = 0; i < months; i++)
        {
            var m = start.AddMonths(i);
            var inMonth = txList.Where(t => t.Date.Year == m.Year && t.Date.Month == m.Month).ToList();
            var inc = inMonth.Where(t => t.Type == "Income")
                .Sum(t => CurrencyService.ConvertToBase(t.Amount, t.CurrencyCode, currencies));
            var exp = inMonth.Where(t => t.Type == "Expense")
                .Sum(t => CurrencyService.ConvertToBase(t.Amount, t.CurrencyCode, currencies));

            result.Add(new MonthlyCashflowDto(m.ToString("MMM"), Math.Round(inc, 2), Math.Round(exp, 2)));
        }

        return result;
    }

    public async Task AddTransactionAsync(Transaction tx)
    {
        await using var db = AppDbContext.Create();
        var currency = await db.Currencies.FindAsync(tx.CurrencyCode);
        tx.ExchangeRateSnapshot = currency?.RateToBase ?? 1m;
        tx.CreatedAt = DateTime.UtcNow;
        db.Transactions.Add(tx);
        await db.SaveChangesAsync();
    }

    public async Task DeleteTransactionAsync(int id)
    {
        await using var db = AppDbContext.Create();
        var tx = await db.Transactions.FindAsync(id);
        if (tx is not null)
        {
            db.Transactions.Remove(tx);
            await db.SaveChangesAsync();
        }
    }
}
