using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using PersonalMoneyManager.Models;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class CurrenciesView : UserControl, IAsyncLoadable
{
    private List<Currency> _rows = new();
    private List<Currency> _filtered = new();

    public CurrenciesView()
    {
        InitializeComponent();
        CmbPresets.ItemsSource = CurrencyService.AvailablePresets;
        CmbPresets.SelectedIndex = 0;
    }

    public async Task LoadDataAsync()
    {
        await AppServices.Currency.SyncLiveRatesAsync();
        await RefreshListAsync();
    }

    private async Task RefreshListAsync()
    {
        _rows = await AppServices.Currency.GetAllAsync();
        var p = AppServices.Theme.Palette;

        if (AppServices.Currency.IsApiConnected)
        {
            LblSyncStatus.Text = "● API Connected • Synced just now ↻";
            LblSyncStatus.Foreground = new SolidColorBrush(p.Income);
            BtnSyncStatus.Background = new SolidColorBrush(p.IncomeSoft);
            BtnSyncStatus.BorderBrush = new SolidColorBrush(p.Income);
        }
        else
        {
            LblSyncStatus.Text = "● Offline Mode • Using cached rates ↻";
            LblSyncStatus.Foreground = new SolidColorBrush(p.Warning);
            BtnSyncStatus.Background = new SolidColorBrush(p.WarningSoft);
            BtnSyncStatus.BorderBrush = new SolidColorBrush(p.Warning);
        }

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var term = TxtSearch.Text?.Trim().ToLowerInvariant() ?? string.Empty;
        _filtered = string.IsNullOrWhiteSpace(term)
            ? _rows
            : _rows.Where(c => c.Code.ToLowerInvariant().Contains(term) || c.Name.ToLowerInvariant().Contains(term)).ToList();

        LblCount.Text = $"({_rows.Count} active)";

        var syncedLabel = AppServices.Currency.LastSyncedAt?.ToString("HH:mm") ?? "Cached";
        GridCurrencies.ItemsSource = _filtered.Select(c =>
        {
            var perUsd = c.RateToBase > 0 ? 1m / c.RateToBase : 1m;
            return new
            {
                CURRENCY = $"{GetFlag(c.Code)} {c.Code} — {c.Name}",
                SYMBOL = c.Symbol,
                RATE_1_USD = perUsd.ToString("0.0000"),
                INVERSE = $"{c.RateToBase:0.0000} USD",
                LAST_UPDATED = c.IsBase ? "Live" : syncedLabel,
                STATUS = c.IsBase ? "Base Currency" : "Active • API"
            };
        }).ToList();
    }

    private static string GetFlag(string code) => code.ToUpperInvariant() switch
    {
        "USD" => "🇺🇸",
        "EUR" => "🇪🇺",
        "TRY" => "🇹🇷",
        "GBP" => "🇬🇧",
        "CAD" => "🇨🇦",
        "JPY" => "🇯🇵",
        "AUD" => "🇦🇺",
        "CHF" => "🇨🇭",
        "SAR" => "🇸🇦",
        "AED" => "🇦🇪",
        "CNY" => "🇨🇳",
        _ => "🌐"
    };

    private async void BtnSync_Click(object? sender, RoutedEventArgs e)
    {
        LblSyncStatus.Text = "↻ Syncing...";
        var (ok, count) = await AppServices.Currency.SyncLiveRatesAsync();
        LblStatus.Text = ok
            ? $"Synced {count} live rate(s) from API."
            : "API unreachable — using cached rates.";
        await RefreshListAsync();
    }

    private void BtnFocusTrack_Click(object? sender, RoutedEventArgs e) => CmbPresets.Focus();

    private async void BtnTrack_Click(object? sender, RoutedEventArgs e)
    {
        if (CmbPresets.SelectedItem is not CurrencyPreset preset) return;
        var added = await AppServices.Currency.TrackPresetAsync(preset);
        LblStatus.Text = added
            ? $"Added {preset.Code} with live rate."
            : $"{preset.Code} is already tracked.";
        await RefreshListAsync();
    }

    private void TxtSearch_TextChanged(object? sender, TextChangedEventArgs e) => ApplyFilter();

    private async void BtnDelete_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridCurrencies.SelectedIndex;
        if (idx < 0 || idx >= _filtered.Count) return;
        var code = _filtered[idx].Code;
        var ok = await AppServices.Currency.DeleteCurrencyAsync(code);
        LblStatus.Text = ok ? $"Removed {code}." : "Cannot remove base or in-use currency.";
        await RefreshListAsync();
    }
}
