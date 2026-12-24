using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class LoginWindow : Window
{
    public event Action? SignedIn;
    public event Action? OpenOnboarding;

    public LoginWindow()
    {
        InitializeComponent();
        TxtEmail.Text = AppServices.Workspace.Company.Email;
        Opened += (_, _) => TxtPassword.Focus();
    }

    private void BtnSignIn_Click(object? sender, RoutedEventArgs e) => TrySignIn();

    private void TxtPassword_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) TrySignIn();
    }

    private async void TrySignIn()
    {
        if (string.IsNullOrWhiteSpace(TxtEmail.Text))
        {
            LblError.Text = "Please enter your work email.";
            return;
        }

        if (await AppServices.Security.IsLockEnabledAsync())
        {
            var ok = await AppServices.Security.VerifyStoredPinAsync(TxtPassword.Text ?? string.Empty);
            if (!ok)
            {
                LblError.Text = "Incorrect PIN / password.";
                return;
            }
        }

        SignedIn?.Invoke();
    }

    private void BtnOnboarding_Click(object? sender, RoutedEventArgs e) => OpenOnboarding?.Invoke();
}
