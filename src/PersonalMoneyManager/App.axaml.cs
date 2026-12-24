using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Services;
using PersonalMoneyManager.Views;

namespace PersonalMoneyManager;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            DatabaseInitializer.InitializeAsync().GetAwaiter().GetResult();
            AppServices.Theme.LoadAsync().GetAwaiter().GetResult();
            AppServices.Workspace.LoadAsync().GetAwaiter().GetResult();
            AppServices.Recurring.ProcessDueRecurringAsync().GetAwaiter().GetResult();

            ShowLogin(desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }

    public static void ShowLogin(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var login = new LoginWindow();
        login.SignedIn += () =>
        {
            var main = new MainWindow();
            desktop.MainWindow = main;
            main.Show();
            login.Close();
        };
        login.OpenOnboarding += () =>
        {
            var wizard = new OnboardingWindow();
            wizard.Completed += () =>
            {
                var main = new MainWindow();
                desktop.MainWindow = main;
                main.Show();
                wizard.Close();
            };
            desktop.MainWindow = wizard;
            wizard.Show();
            login.Close();
        };
        desktop.MainWindow = login;
        login.Show();
    }
}
