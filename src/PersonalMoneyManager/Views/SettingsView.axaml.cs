using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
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
        TxtDbPath.Text = $"Database Location: {AppDbContext.DatabasePath}";
    }

    public async Task LoadDataAsync()
    {
        var enabled = await AppServices.Security.IsLockEnabledAsync();
        LblLockState.Text = enabled
            ? "Status: Lock screen is ENABLED (salted PBKDF2-SHA256)"
            : "Status: Lock screen is DISABLED — protect your data with a local PIN or password.";
        BtnDisableLock.IsVisible = enabled;
        UpdateThemeCards();
    }

    private void UpdateThemeCards()
    {
        var isLight = AppServices.Theme.CurrentTheme == "Light";
        var p = AppServices.Theme.Palette;

        BtnLightCard.BorderBrush = new SolidColorBrush(isLight ? p.Accent : p.Border);
        BtnDarkCard.BorderBrush = new SolidColorBrush(!isLight ? p.Accent : p.Border);

        LblLightTitle.Text = isLight ? "Light Mode (Active)" : "Light Mode";
        LblLightTitle.Foreground = new SolidColorBrush(isLight ? p.Accent : p.TextPrimary);

        LblDarkTitle.Text = !isLight ? "Dark Mode (Active)" : "Dark Mode";
        LblDarkTitle.Foreground = new SolidColorBrush(!isLight ? p.Accent : p.TextPrimary);
    }

    private async void BtnSelectLight_Click(object? sender, RoutedEventArgs e)
    {
        await AppServices.Theme.SetThemeAsync("Light");
        _onThemeChanged();
        UpdateThemeCards();
        LblStatus.Text = "Theme switched to Light.";
    }

    private async void BtnSelectDark_Click(object? sender, RoutedEventArgs e)
    {
        await AppServices.Theme.SetThemeAsync("Dark");
        _onThemeChanged();
        UpdateThemeCards();
        LblStatus.Text = "Theme switched to Dark.";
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
