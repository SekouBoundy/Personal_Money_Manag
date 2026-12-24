using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class LoginWindow : Window
{
    public event Action? SignedIn;
    public event Action? OpenOnboarding;
    private bool _showPassword;

    public LoginWindow()
    {
        InitializeComponent();
        TxtEmail.Text = AppServices.Workspace.Company.Email;
        TxtPassword.Text = "demo1234";
        Opened += (_, _) => TxtPassword.Focus();
    }

    private void BtnTogglePw_Click(object? sender, RoutedEventArgs e)
    {
        _showPassword = !_showPassword;
        TxtPassword.PasswordChar = _showPassword ? '\0' : '•';
        LblTogglePw.Text = _showPassword ? "Hide" : "Show";
    }

    private void BtnSignIn_Click(object? sender, RoutedEventArgs e) => TrySignIn();

    private void TxtInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) TrySignIn();
    }

    private async void TrySignIn()
    {
        ErrorBanner.IsVisible = false;

        if (string.IsNullOrWhiteSpace(TxtEmail.Text) || !TxtEmail.Text.Contains('@'))
        {
            ShowError("Please enter a valid work email address.");
            TxtEmail.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(TxtPassword.Text))
        {
            ShowError("Please enter your password.");
            TxtPassword.Focus();
            return;
        }

        BtnSignIn.IsEnabled = false;
        BtnSignIn.Content = "Signing in...";

        try
        {
            if (await AppServices.Security.IsLockEnabledAsync())
            {
                var ok = await AppServices.Security.VerifyStoredPinAsync(TxtPassword.Text);
                if (!ok)
                {
                    ShowError("Incorrect password or PIN. Please try again.");
                    TxtPassword.Focus();
                    return;
                }
            }

            SignedIn?.Invoke();
        }
        finally
        {
            BtnSignIn.IsEnabled = true;
            BtnSignIn.Content = "Sign In to Workspace →";
        }
    }

    private void ShowError(string message)
    {
        LblError.Text = message;
        ErrorBanner.IsVisible = true;
    }

    private void BtnOnboarding_Click(object? sender, RoutedEventArgs e) => OpenOnboarding?.Invoke();

    private async void BtnSupport_Click(object? sender, RoutedEventArgs e)
    {
        var dlg = new Window
        {
            Title = "Workspace Support",
            Width = 420,
            Height = 190,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Avalonia.Thickness(24),
                Spacing = 10,
                Children =
                {
                    new TextBlock { Text = "Local Vault Support", FontSize = 16, FontWeight = Avalonia.Media.FontWeight.Bold },
                    new TextBlock
                    {
                        Text = $"Your BizFlow workspace runs locally on SQLite.\nDatabase path:\n{AppDbContext.DatabasePath}",
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                        FontSize = 12
                    }
                }
            }
        };
        await dlg.ShowDialog(this);
    }
}
