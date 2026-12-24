using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class SettingsView : UserControl, IAsyncLoadable
{
    private readonly Action _onThemeChanged;

    public SettingsView() : this(() => { }) { }

    public SettingsView(Action onThemeChanged)
    {
        _onThemeChanged = onThemeChanged;
        InitializeComponent();
        TxtDbPath.Text = AppDbContext.DatabasePath;
    }

    public async Task LoadDataAsync()
    {
        var enabled = await AppServices.Security.IsLockEnabledAsync();
        LblLockState.Text = enabled ? "Status: Lock screen is ENABLED" : "Status: Lock screen is DISABLED";
        BtnDisableLock.IsVisible = enabled;
    }

    private async void BtnToggleTheme_Click(object? sender, RoutedEventArgs e)
    {
        var next = await AppServices.Theme.ToggleAsync();
        _onThemeChanged();
        LblStatus.Text = $"Theme switched to {next}.";
    }

    private async void BtnSavePin_Click(object? sender, RoutedEventArgs e)
    {
        var pin = TxtPin.Text ?? string.Empty;
        var confirm = TxtConfirm.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(pin) || pin.Length < 4)
        {
            LblStatus.Text = "PIN / password must be at least 4 characters.";
            return;
        }
        if (pin != confirm)
        {
            LblStatus.Text = "Entries do not match.";
            return;
        }

        await AppServices.Security.SetPinAsync(pin);
        TxtPin.Text = string.Empty;
        TxtConfirm.Text = string.Empty;
        LblStatus.Text = "Local lock screen enabled.";
        await LoadDataAsync();
    }

    private async void BtnDisableLock_Click(object? sender, RoutedEventArgs e)
    {
        await AppServices.Security.DisableLockAsync();
        LblStatus.Text = "Local lock screen disabled.";
        await LoadDataAsync();
    }
}
