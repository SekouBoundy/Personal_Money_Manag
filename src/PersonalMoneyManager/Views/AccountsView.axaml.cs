using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class AccountsView : UserControl, IAsyncLoadable
{
    private readonly Action<string> _navigate;
    private List<AccountBalanceDto> _rows = new();

    public AccountsView() : this(_ => { }) { }

    public AccountsView(Action<string> navigate)
    {
        _navigate = navigate;
        InitializeComponent();
    }

    public async Task LoadDataAsync()
    {
        var currencies = await AppServices.Currency.GetAllAsync();
        CmbCurrency.ItemsSource = currencies;
        if (currencies.Count > 0 && CmbCurrency.SelectedIndex < 0)
            CmbCurrency.SelectedIndex = 0;

        _rows = await AppServices.Finance.GetAccountsWithBalancesAsync();
        var p = AppServices.Theme.Palette;

        AccountsCards.ItemsSource = _rows.Select(r =>
        {
            var isSavings = r.Account.Type == "Savings";
            return new
            {
                r.Account.Id,
                r.Account.Name,
                TypeUpper = r.Account.Type.ToUpperInvariant(),
                BalanceFormatted = $"{r.Balance:N2} {r.Account.CurrencyCode}",
                BalanceBrush = new SolidColorBrush(isSavings ? p.Income : p.TextPrimary),
                Subtitle = $"Currency: {r.Account.CurrencyCode} • ≈ ${r.BalanceInBase:N2} USD"
            };
        }).ToList();

        LblEmpty.IsVisible = _rows.Count == 0;
    }

    private void BtnTransfer_Click(object? sender, RoutedEventArgs e) => _navigate("Transactions");
    private void BtnFocusAdd_Click(object? sender, RoutedEventArgs e) => TxtName.Focus();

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
        TxtInitial.Text = "0.00";
        LblStatus.Text = "Account created.";
        await LoadDataAsync();
    }

    private async void BtnDeleteCard_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int id }) return;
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
