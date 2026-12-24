using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class MainWindow : Window
{
    private readonly Dictionary<string, UserControl> _pages;
    private readonly Dictionary<string, Button> _navButtons;
    private string _activeKey = "Dashboard";

    public MainWindow()
    {
        InitializeComponent();

        _pages = new Dictionary<string, UserControl>
        {
            ["Dashboard"] = new DashboardView(Navigate),
            ["Accounts"] = new AccountsView(Navigate),
            ["Transactions"] = new TransactionsView(),
            ["Budgets"] = new BudgetsView(),
            ["Recurring"] = new RecurringView(),
            ["GoalsAndDebts"] = new GoalsDebtsView(),
            ["Categories"] = new CategoriesView(),
            ["Currencies"] = new CurrenciesView(),
            ["ImportExport"] = new ImportExportView(),
            ["Settings"] = new SettingsView(OnThemeUpdated)
        };

        _navButtons = new Dictionary<string, Button>
        {
            ["Dashboard"] = BtnNavDashboard,
            ["Accounts"] = BtnNavAccounts,
            ["Transactions"] = BtnNavTransactions,
            ["Budgets"] = BtnNavBudgets,
            ["Recurring"] = BtnNavRecurring,
            ["GoalsAndDebts"] = BtnNavGoals,
            ["Categories"] = BtnNavCategories,
            ["Currencies"] = BtnNavCurrencies,
            ["ImportExport"] = BtnNavImportExport,
            ["Settings"] = BtnNavSettings
        };

        Opened += (_, _) =>
        {
            UpdateThemeButtonText();
            Navigate("Dashboard");
        };
    }

    private void NavButton_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string key })
            Navigate(key);
    }

    public async void Navigate(string key)
    {
        if (!_pages.TryGetValue(key, out var control)) return;
        _activeKey = key;
        ContentHost.Content = control;
        HighlightActiveNav();

        if (control is IAsyncLoadable loadable)
            await loadable.LoadDataAsync();
    }

    private void HighlightActiveNav()
    {
        var p = AppServices.Theme.Palette;
        foreach (var (key, btn) in _navButtons)
        {
            if (key == _activeKey)
            {
                btn.Background = new SolidColorBrush(p.Accent);
                btn.Foreground = Brushes.White;
                btn.FontWeight = FontWeight.SemiBold;
            }
            else
            {
                btn.Background = Brushes.Transparent;
                btn.Foreground = new SolidColorBrush(p.TextPrimary);
                btn.FontWeight = FontWeight.Normal;
            }
        }
    }

    private void UpdateThemeButtonText()
    {
        BtnToggleTheme.Content = AppServices.Theme.CurrentTheme == "Light"
            ? "Switch to Dark Mode"
            : "Switch to Light Mode";
        HighlightActiveNav();
    }

    private void OnThemeUpdated()
    {
        UpdateThemeButtonText();
        if (_pages["Dashboard"] is DashboardView dash)
            dash.RedrawCharts();
    }

    private async void BtnToggleTheme_Click(object? sender, RoutedEventArgs e)
    {
        await AppServices.Theme.ToggleAsync();
        OnThemeUpdated();
    }

    private async void BtnLock_Click(object? sender, RoutedEventArgs e)
    {
        if (!await AppServices.Security.IsLockEnabledAsync())
        {
            var msg = new Window
            {
                Title = "Lock App",
                Width = 360,
                Height = 140,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                CanResize = false,
                Content = new StackPanel
                {
                    Margin = new Avalonia.Thickness(20),
                    Spacing = 12,
                    Children =
                    {
                        new TextBlock { Text = "Enable PIN/Password lock first in Settings.", TextWrapping = TextWrapping.Wrap }
                    }
                }
            };
            await msg.ShowDialog(this);
            return;
        }

        Hide();
        var lockWindow = new LockWindow();
        var unlocked = false;
        lockWindow.Unlocked += () =>
        {
            unlocked = true;
            lockWindow.Close();
        };
        await lockWindow.ShowDialog(this);
        if (unlocked)
            Show();
        else
            Close();
    }
}
