using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class BudgetsView : UserControl, IAsyncLoadable
{
    private DateTime _selectedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private List<BudgetProgressDto> _rows = new();

    public BudgetsView() => InitializeComponent();

    public async Task LoadDataAsync()
    {
        LblMonth.Text = _selectedMonth.ToString("MMMM yyyy");
        await using var db = AppDbContext.Create();
        var cats = await db.Categories.Where(c => c.Type == "Expense").OrderBy(c => c.Name).ToListAsync();
        CmbCategory.ItemsSource = cats;
        if (cats.Count > 0 && CmbCategory.SelectedIndex < 0) CmbCategory.SelectedIndex = 0;

        var curs = await db.Currencies.OrderByDescending(c => c.IsBase).ThenBy(c => c.Code).ToListAsync();
        CmbCurrency.ItemsSource = curs;
        if (curs.Count > 0 && CmbCurrency.SelectedIndex < 0) CmbCurrency.SelectedIndex = 0;

        _rows = await AppServices.Finance.GetBudgetProgressAsync(_selectedMonth.Year, _selectedMonth.Month);
        GridBudgets.ItemsSource = _rows.Select(b => new
        {
            Category = b.Budget.Category?.Name ?? "",
            Spent = $"{b.SpentInBudgetCurrency:N2} {b.Budget.CurrencyCode}",
            Limit = $"{b.Budget.LimitAmount:N2} {b.Budget.CurrencyCode}",
            Used = $"{b.PercentUsed:0.0}%",
            AlertAt = $"{b.Budget.AlertThresholdPercent}%",
            Status = b.IsExceeded ? "EXCEEDED" : b.IsWarning ? "WARNING" : "OK"
        }).ToList();
    }

    private async void BtnPrev_Click(object? sender, RoutedEventArgs e) { _selectedMonth = _selectedMonth.AddMonths(-1); await LoadDataAsync(); }
    private async void BtnNext_Click(object? sender, RoutedEventArgs e) { _selectedMonth = _selectedMonth.AddMonths(1); await LoadDataAsync(); }

    private async void BtnSave_Click(object? sender, RoutedEventArgs e)
    {
        if (CmbCategory.SelectedItem is not Category cat || !decimal.TryParse(TxtLimit.Text, out var limit) || limit <= 0)
        {
            LblStatus.Text = "Select a category and enter a valid positive limit.";
            return;
        }

        var currency = (CmbCurrency.SelectedItem as Currency)?.Code ?? "USD";
        var threshold = (int)(NumThreshold.Value ?? 80);

        await using var db = AppDbContext.Create();
        var existing = await db.Budgets.FirstOrDefaultAsync(b => b.CategoryId == cat.Id && b.Year == _selectedMonth.Year && b.Month == _selectedMonth.Month);
        if (existing is null)
        {
            db.Budgets.Add(new Budget
            {
                CategoryId = cat.Id,
                Year = _selectedMonth.Year,
                Month = _selectedMonth.Month,
                LimitAmount = limit,
                CurrencyCode = currency,
                AlertThresholdPercent = threshold
            });
        }
        else
        {
            existing.LimitAmount = limit;
            existing.CurrencyCode = currency;
            existing.AlertThresholdPercent = threshold;
        }
        await db.SaveChangesAsync();
        TxtLimit.Text = string.Empty;
        LblStatus.Text = "Budget saved.";
        await LoadDataAsync();
    }

    private async void BtnDelete_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridBudgets.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count) return;

        await using var db = AppDbContext.Create();
        var entity = await db.Budgets.FindAsync(_rows[idx].Budget.Id);
        if (entity is not null)
        {
            db.Budgets.Remove(entity);
            await db.SaveChangesAsync();
            LblStatus.Text = "Budget deleted.";
            await LoadDataAsync();
        }
    }
}
