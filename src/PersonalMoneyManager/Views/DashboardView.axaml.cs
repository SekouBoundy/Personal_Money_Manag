using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class DashboardView : UserControl, IAsyncLoadable
{
    private DateTime _selectedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private List<MonthlyCashflowDto> _cashflow = new();
    private List<CategorySliceDto> _slices = new();

    public DashboardView()
    {
        InitializeComponent();
    }

    public async Task LoadDataAsync()
    {
        LblMonth.Text = _selectedMonth.ToString("MMMM yyyy");
        var summary = await AppServices.Finance.GetDashboardSummaryAsync(_selectedMonth.Year, _selectedMonth.Month);
        var sym = summary.BaseCurrencySymbol;

        LblBalanceValue.Text = $"{sym}{summary.TotalBalance:N2}";
        LblIncomeValue.Text = $"{sym}{summary.MonthlyIncome:N2}";
        LblExpenseValue.Text = $"{sym}{summary.MonthlyExpense:N2}";
        LblNetValue.Text = $"{(summary.MonthlyNet >= 0 ? "+" : "-")}{sym}{Math.Abs(summary.MonthlyNet):N2}";
        LblGoalsSummary.Text = $"Savings Goals:\n{sym}{summary.TotalSavingsGoalsCurrent:N2} / {sym}{summary.TotalSavingsGoalsTarget:N2}";
        LblDebtsSummary.Text = $"You owe: {sym}{summary.TotalOwedByMe:N2}\nOwed to you: {sym}{summary.TotalOwedToMe:N2}";
        LblAlertStatus.Text = summary.ActiveBudgetAlerts > 0
            ? $"{summary.ActiveBudgetAlerts} budget alert(s) need attention"
            : "All budgets within limit";

        _cashflow = await AppServices.Finance.GetMonthlyCashflowAsync(6);
        _slices = await AppServices.Finance.GetCategoryBreakdownAsync(_selectedMonth.Year, _selectedMonth.Month);

        var accounts = await AppServices.Finance.GetAccountsWithBalancesAsync();
        GridAccounts.ItemsSource = accounts.Select(a => new
        {
            Account = a.Account.Name,
            Type = a.Account.Type,
            Balance = $"{a.Balance:N2} {a.Account.CurrencyCode}",
            InUSD = $"${a.BalanceInBase:N2}"
        }).ToList();

        BarChart.SetData(_cashflow);
        DonutChart.SetData(_slices);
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
}
