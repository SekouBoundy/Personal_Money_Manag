using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class LockWindow : Window
{
    public event Action? Unlocked;

    public LockWindow()
    {
        InitializeComponent();
        Opened += (_, _) => TxtPin.Focus();
    }

    private async void BtnUnlock_Click(object? sender, RoutedEventArgs e)
    {
        await TryUnlockAsync();
    }

    private async void TxtPin_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await TryUnlockAsync();
    }

    private async System.Threading.Tasks.Task TryUnlockAsync()
    {
        var pin = TxtPin.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(pin))
        {
            LblError.Text = "Please enter your PIN or password.";
            return;
        }

        var ok = await AppServices.Security.VerifyStoredPinAsync(pin);
        if (ok)
        {
            Unlocked?.Invoke();
        }
        else
        {
            LblError.Text = "Incorrect PIN or password. Try again.";
            TxtPin.Text = string.Empty;
            TxtPin.Focus();
        }
    }
}
