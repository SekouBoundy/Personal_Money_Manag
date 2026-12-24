using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class AccountsView : UserControl, IAsyncLoadable
{
    private List<AccountBalanceDto> _rows = new();

    public AccountsView()
    {
        InitializeComponent();
    }

    public async Task LoadDataAsync()
    {
        var currencies = await AppServices.Currency.GetAllAsync();
        CmbCurrency.ItemsSource = currencies;
        if (currencies.Count > 0 && CmbCurrency.SelectedIndex < 0)
            CmbCurrency.SelectedIndex = 0;

        _rows = await AppServices.Finance.GetAccountsWithBalancesAsync();
        GridAccounts.ItemsSource = _rows.Select(r => new
        {
            r.Account.Id,
            r.Account.Name,
            r.Account.Type,
            Currency = r.Account.CurrencyCode,
            Balance = $"{r.Balance:N2}",
            InUSD = $"${r.BalanceInBase:N2}"
        }).ToList();
    }

    private async void BtnAdd_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtName.Text) || !decimal.TryParse(TxtInitial.Text, out var initial))
        {
            LblStatus.Text = "Enter a valid account name and initial balance.";
            return;
        }

        var type = (CmbType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Bank";
        var currency = (CmbCurrency.SelectedItem as Currency)?.Code ?? "USD";

        await using var db = AppDbContext.Create();
        db.Accounts.Add(new Account
        {
            Name = TxtName.Text.Trim(),
            Type = type,
            CurrencyCode = currency,
            InitialBalance = initial
        });
        await db.SaveChangesAsync();

        TxtName.Text = string.Empty;
        TxtInitial.Text = "0";
        LblStatus.Text = "Account created.";
        await LoadDataAsync();
    }

    private async void BtnDelete_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridAccounts.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count) return;

        var id = _rows[idx].Account.Id;
        await using var db = AppDbContext.Create();
        var entity = await db.Accounts.FindAsync(id);
        if (entity is not null)
        {
            db.Accounts.Remove(entity);
            await db.SaveChangesAsync();
            LblStatus.Text = "Account deleted.";
            await LoadDataAsync();
        }
    }
}
