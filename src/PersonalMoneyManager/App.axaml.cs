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
            AppServices.Recurring.ProcessDueRecurringAsync().GetAwaiter().GetResult();

            var lockEnabled = AppServices.Security.IsLockEnabledAsync().GetAwaiter().GetResult();
            if (lockEnabled)
            {
                var lockWindow = new LockWindow();
                lockWindow.Unlocked += () =>
                {
                    var main = new MainWindow();
                    desktop.MainWindow = main;
                    main.Show();
                    lockWindow.Close();
                };
                desktop.MainWindow = lockWindow;
            }
            else
            {
                desktop.MainWindow = new MainWindow();
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
