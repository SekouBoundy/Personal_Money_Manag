using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using PersonalMoneyManager.Models;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class CurrenciesView : UserControl, IAsyncLoadable
{
    private List<Currency> _rows = new();

    public CurrenciesView() => InitializeComponent();

    public async Task LoadDataAsync()
    {
        _rows = await AppServices.Currency.GetAllAsync();
        var tryRow = _rows.FirstOrDefault(c => c.Code == "TRY");
        if (tryRow is not null && tryRow.RateToBase > 0)
            LblSecondaryRate.Text = $"Manual Rate: 1 USD = {1m / tryRow.RateToBase:N2} TRY";

        GridCurrencies.ItemsSource = _rows.Select(c => new
        {
            CODE = c.Code,
            CURRENCY_NAME = c.Name,
            SYMBOL = c.Symbol,
            RATE_TO_BASE = c.RateToBase.ToString("0.######"),
            BASE = c.IsBase ? "Default" : ""
        }).ToList();
    }

    private async void BtnSave_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtCode.Text) ||
            string.IsNullOrWhiteSpace(TxtName.Text) ||
            string.IsNullOrWhiteSpace(TxtSymbol.Text) ||
            !decimal.TryParse(TxtRate.Text, out var rate) || rate <= 0)
        {
            LblStatus.Text = "Fill Code, Name, Symbol, and a positive rate.";
            return;
        }

        var code = TxtCode.Text.Trim().ToUpperInvariant();
        await AppServices.Currency.SaveCurrencyAsync(new Currency
        {
            Code = code,
            Name = TxtName.Text.Trim(),
            Symbol = TxtSymbol.Text.Trim(),
            RateToBase = rate
        });
        LblStatus.Text = $"Saved {code}.";
        TxtCode.Text = string.Empty;
        TxtName.Text = string.Empty;
        TxtSymbol.Text = string.Empty;
        TxtRate.Text = string.Empty;
        await LoadDataAsync();
    }

    private void BtnEdit_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridCurrencies.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count) return;
        var c = _rows[idx];
        TxtCode.Text = c.Code;
        TxtName.Text = c.Name;
        TxtSymbol.Text = c.Symbol;
        TxtRate.Text = c.RateToBase.ToString("0.######");
    }

    private async void BtnDelete_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridCurrencies.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count) return;
        var ok = await AppServices.Currency.DeleteCurrencyAsync(_rows[idx].Code);
        LblStatus.Text = ok ? "Currency deleted." : "Cannot delete base or in-use currency.";
        await LoadDataAsync();
    }
}
