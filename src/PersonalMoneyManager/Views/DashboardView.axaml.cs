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
    private List<CategorySliceDto> _slices = new();
    private string _baseSymbol = "$";

    public DashboardView() : this(_ => { }) { }

    public DashboardView(Action<string> navigate)
    {
        _navigate = navigate;
        InitializeComponent();
    }

    public async Task LoadDataAsync()
    {
        LblMonth.Text = _selectedMonth.ToString("MMMM yyyy");
        LblChartMonth.Text = _selectedMonth.ToString("MMM yyyy");

        var summary = await AppServices.Finance.GetDashboardSummaryAsync(_selectedMonth.Year, _selectedMonth.Month);
        _baseSymbol = summary.BaseCurrencySymbol;
        var sym = _baseSymbol;

        LblBalanceValue.Text = $"{sym}{summary.TotalBalance:N2}";
        LblIncomeValue.Text = $"{sym}{summary.MonthlyIncome:N2}";
        LblExpenseValue.Text = $"{sym}{summary.MonthlyExpense:N2}";
        LblNetValue.Text = $"{(summary.MonthlyNet >= 0 ? "+" : "-")}{sym}{Math.Abs(summary.MonthlyNet):N2}";
        var p = AppServices.Theme.Palette;
        LblNetValue.Foreground = new SolidColorBrush(summary.MonthlyNet >= 0 ? p.Income : p.Expense);

        var savingsRate = summary.MonthlyIncome > 0
            ? Math.Max(0, (double)(summary.MonthlyNet / summary.MonthlyIncome) * 100.0)
            : 0;
        LblSavingsRate.Text = $"{savingsRate:0.0}% savings rate";

        LblGoalsTotal.Text = $"{sym}{summary.TotalSavingsGoalsCurrent:N0} / {sym}{summary.TotalSavingsGoalsTarget:N0}";
        LblOwedByMe.Text = $"{sym}{summary.TotalOwedByMe:N2}";
        LblOwedToMe.Text = $"{sym}{summary.TotalOwedToMe:N2}";

        LblAlertStatus.Text = summary.ActiveBudgetAlerts > 0
            ? $"{summary.ActiveBudgetAlerts} budget alert(s) need attention"
            : "All budgets within limit";
        AlertBanner.Background = new SolidColorBrush(summary.ActiveBudgetAlerts > 0 ? p.WarningSoft : p.IncomeSoft);
        LblAlertStatus.Foreground = new SolidColorBrush(summary.ActiveBudgetAlerts > 0 ? p.Warning : p.Income);

        _cashflow = await AppServices.Finance.GetMonthlyCashflowAsync(6);
        _slices = await AppServices.Finance.GetCategoryBreakdownAsync(_selectedMonth.Year, _selectedMonth.Month);

        var accounts = await AppServices.Finance.GetAccountsWithBalancesAsync();
        LblBalanceSub.Text = $"Across {accounts.Count} active account(s)";
        GridAccounts.ItemsSource = accounts.Select(a => new
        {
            ACCOUNT = a.Account.Name,
            TYPE = a.Account.Type,
            BALANCE = $"{a.Balance:N2} {a.Account.CurrencyCode}",
            IN_USD = $"${a.BalanceInBase:N2}"
        }).ToList();

        await using var db = AppDbContext.Create();
        var goals = await db.SavingsGoals.OrderBy(g => g.IsCompleted).ThenBy(g => g.Name).Take(3).ToListAsync();
        GoalsList.ItemsSource = goals.Select(g =>
        {
            var pct = g.TargetAmount > 0 ? Math.Clamp((double)(g.CurrentAmount / g.TargetAmount) * 100.0, 0, 100) : 0;
            return new { g.Name, Percent = pct, PercentText = $"{pct:0}%" };
        }).ToList();
        LblNoGoals.IsVisible = goals.Count == 0;

        BarChart.SetData(_cashflow);
        DonutChart.SetData(_slices, _baseSymbol);
    }

    public void RedrawCharts()
    {
        BarChart.InvalidateVisual();
        DonutChart.InvalidateVisual();
    }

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
    private void BtnAddTransaction_Click(object? sender, RoutedEventArgs e) => _navigate("Transactions");
    private void BtnManageAccounts_Click(object? sender, RoutedEventArgs e) => _navigate("Accounts");
}
