using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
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
        var p = AppServices.Theme.Palette;

        BudgetCards.ItemsSource = _rows.Select(b =>
        {
            var status = b.IsExceeded ? "EXCEEDED" : b.IsWarning ? "WARNING" : "OK";
            var statusColor = b.IsExceeded ? p.Expense : b.IsWarning ? p.Warning : p.Income;
            var badgeBg = b.IsExceeded ? p.ExpenseSoft : b.IsWarning ? p.WarningSoft : p.IncomeSoft;
            var cardBorder = b.IsExceeded ? p.Expense : b.IsWarning ? p.Warning : p.Border;
            var diff = b.Budget.LimitAmount - b.SpentInBudgetCurrency;
            var subText = diff >= 0
                ? $"{b.PercentUsed:0}% used • {diff:N2} {b.Budget.CurrencyCode} left"
                : $"{b.PercentUsed:0}% used • {Math.Abs(diff):N2} {b.Budget.CurrencyCode} over";

            return new
            {
                BudgetId = b.Budget.Id,
                CategoryName = b.Budget.Category?.Name ?? "",
                Status = status,
                StatusBrush = new SolidColorBrush(statusColor),
                BadgeBgBrush = new SolidColorBrush(badgeBg),
                CardBorderBrush = new SolidColorBrush(cardBorder),
                SpentLimitText = $"{b.SpentInBudgetCurrency:N0} / {b.Budget.LimitAmount:N0} {b.Budget.CurrencyCode}",
                PercentClamped = Math.Clamp(b.PercentUsed, 0, 100),
                SubText = subText,
                SubBrush = new SolidColorBrush(b.IsExceeded || b.IsWarning ? statusColor : p.TextSecondary)
            };
        }).ToList();

        LblEmpty.IsVisible = _rows.Count == 0;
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

    private async void BtnDeleteCard_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int id }) return;
        await using var db = AppDbContext.Create();
        var entity = await db.Budgets.FindAsync(id);
        if (entity is not null)
        {
            db.Budgets.Remove(entity);
            await db.SaveChangesAsync();
            LblStatus.Text = "Budget deleted.";
            await LoadDataAsync();
        }
    }
}
