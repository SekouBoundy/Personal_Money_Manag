using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class DashboardView : UserControl, IAsyncLoadable
{
    private readonly Action<string> _navigate;
    private DateTime _selectedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private List<MonthlyCashflowDto> _cashflow = new();

    public DashboardView() : this(_ => { }) { }

    public DashboardView(Action<string> navigate)
    {
        _navigate = navigate;
        InitializeComponent();
    }

    public async Task LoadDataAsync()
    {
        var company = AppServices.Workspace.Company;
        var cfg = AppServices.Workspace.Config;
        var p = AppServices.Theme.Palette;

        LblMonth.Text = _selectedMonth.ToString("MMM yyyy");
        LblSubheader.Text = $"{_selectedMonth:MMMM yyyy} • {company.BusinessType} Preset (Customizable)";
        LblRevHeader.Text = $"REVENUE ({_selectedMonth:MMM})".ToUpperInvariant();
        LblOpexHeader.Text = $"OPEX ({_selectedMonth:MMM})".ToUpperInvariant();

        OverdueCard.IsVisible = cfg.ShowOverdueAlertsCard;
        TaxCard.IsVisible = cfg.ShowTaxVatCard;

        var summary = await AppServices.Finance.GetDashboardSummaryAsync(_selectedMonth.Year, _selectedMonth.Month);
        var sym = summary.BaseCurrencySymbol;

        LblBalanceValue.Text = $"{sym}{summary.TotalBalance:N2}";
        LblIncomeValue.Text = $"{sym}{summary.MonthlyIncome:N2}";
        LblExpenseValue.Text = $"{sym}{summary.MonthlyExpense:N2}";
        LblNetValue.Text = $"{(summary.MonthlyNet >= 0 ? "+" : "-")}{sym}{Math.Abs(summary.MonthlyNet):N2}";
        LblNetValue.Foreground = new SolidColorBrush(summary.MonthlyNet >= 0 ? p.Income : p.Expense);

        var margin = summary.MonthlyIncome > 0
            ? (double)(summary.MonthlyNet / summary.MonthlyIncome) * 100.0
            : 0;
        LblMarginBadge.Text = $"{margin:0.1}% Margin";
        LblMarginBadge.Foreground = new SolidColorBrush(margin >= 0 ? p.Income : p.Expense);

        var accounts = await AppServices.Finance.GetAccountsWithBalancesAsync();
        LblBalanceSub.Text = $"{accounts.Count} Business Account(s)";

        _cashflow = await AppServices.Finance.GetMonthlyCashflowAsync(6);
        if (_cashflow.Count >= 2)
            LblChartRange.Text = $"{_cashflow.First().Label} – {_cashflow.Last().Label}";
        BarChart.SetData(_cashflow);

        // Tax / VAT estimate
        var vatRate = company.DefaultTaxRate;
        var estVat = summary.MonthlyIncome * (vatRate / 100m);
        LblVatLabel.Text = $"Estimated VAT Payable ({vatRate:0.#}%)";
        LblVatAmount.Text = $"{sym}{estVat:N2}";

        await using var db = AppDbContext.Create();
        var nextExpense = await db.RecurringTransactions
            .Where(r => r.IsActive && r.Type == "Expense")
            .OrderBy(r => r.NextDueDate)
            .FirstOrDefaultAsync();
        LblNextPayroll.Text = nextExpense is not null
            ? $"{nextExpense.Title}: {nextExpense.Amount:N2} {nextExpense.CurrencyCode}"
            : "No active recurring OPEX";

        var invoices = await db.Invoices
            .Where(i => i.Direction == "Receivable" && i.Status != "Paid")
            .OrderBy(i => i.DueDate)
            .Take(3)
            .ToListAsync();

        OverdueList.ItemsSource = invoices.Select(inv =>
        {
            var isOverdue = inv.Status == "Overdue" || inv.DueDate < DateTime.Today;
            var days = (DateTime.Today - inv.DueDate).Days;
            var sub = isOverdue
                ? $"Overdue by {Math.Max(1, days)} day(s)"
                : $"Due {inv.DueDate:MMM dd, yyyy}";
            return new
            {
                Title = $"{inv.InvoiceNumber} • {inv.PartyName}",
                StatusText = isOverdue ? "OVERDUE" : "PENDING",
                Subtitle = sub,
                AmountText = $"{sym}{inv.Amount:N2}",
                BgBrush = new SolidColorBrush(isOverdue ? p.ExpenseSoft : p.WarningSoft),
                PillBg = new SolidColorBrush(p.CardBg),
                BorderBrush = new SolidColorBrush(isOverdue ? p.Expense : p.Warning),
                SubBrush = new SolidColorBrush(isOverdue ? p.Expense : p.Warning)
            };
        }).ToList();
        LblNoOverdue.IsVisible = invoices.Count == 0;
    }

    public void RedrawCharts() => BarChart.InvalidateVisual();

    private async void BtnPrevMonth_Click(object? sender, RoutedEventArgs e)
    {
        _selectedMonth = _selectedMonth.AddMonths(-1);
        await LoadDataAsync();
    }

    private async void BtnNextMonth_Click(object? sender, RoutedEventArgs e)
    {
        _selectedMonth = _selectedMonth.AddMonths(1);
        await LoadDataAsync();
    }

    private async void BtnRefresh_Click(object? sender, RoutedEventArgs e) => await LoadDataAsync();
    private void BtnCustomize_Click(object? sender, RoutedEventArgs e) => _navigate("Customize");
    private void BtnNewInvoice_Click(object? sender, RoutedEventArgs e) => _navigate("Invoices");
    private void BtnRecurring_Click(object? sender, RoutedEventArgs e) => _navigate("Recurring");
}
