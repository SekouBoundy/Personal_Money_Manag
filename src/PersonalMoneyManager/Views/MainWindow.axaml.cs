using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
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
            ["Invoices"] = new InvoicesView(),
            ["Budgets"] = new BudgetsView(),
            ["Recurring"] = new RecurringView(),
            ["Categories"] = new CategoriesView(),
            ["Currencies"] = new CurrenciesView(),
            ["ImportExport"] = new ImportExportView(),
            ["Customize"] = new CustomizeWorkspaceView(),
            ["Settings"] = new SettingsView(OnThemeUpdated)
        };

        _navButtons = new Dictionary<string, Button>
        {
            ["Dashboard"] = BtnNavDashboard,
            ["Accounts"] = BtnNavAccounts,
            ["Transactions"] = BtnNavTransactions,
            ["Invoices"] = BtnNavInvoices,
            ["Budgets"] = BtnNavBudgets,
            ["Recurring"] = BtnNavRecurring,
            ["Categories"] = BtnNavCategories,
            ["Currencies"] = BtnNavCurrencies,
            ["ImportExport"] = BtnNavImportExport,
            ["Customize"] = BtnNavCustomize,
            ["Settings"] = BtnNavSettings
        };

        AppServices.Workspace.WorkspaceChanged += ApplyWorkspaceConfig;

        Opened += async (_, _) =>
        {
            ApplyWorkspaceConfig();
            UpdateThemeButtonText();
            Navigate("Dashboard");
            await LoadAiChatAsync();
        };
    }

    private void ApplyWorkspaceConfig()
    {
        var company = AppServices.Workspace.Company;
        var cfg = AppServices.Workspace.Config;

        LblCompanyName.Text = company.Name;
        LblCompanySub.Text = $"{company.BusinessType} Preset • {company.BaseCurrency}";

        BtnNavInvoices.IsVisible = cfg.ShowInvoicesAR || cfg.ShowVendorBillsAP;
        AiPanel.IsVisible = cfg.ShowAiAdvisor;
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
            else if (key == "Customize")
            {
                btn.Background = new SolidColorBrush(Color.FromArgb(20, p.Accent.R, p.Accent.G, p.Accent.B));
                btn.Foreground = new SolidColorBrush(p.Accent);
                btn.FontWeight = FontWeight.Medium;
            }
            else
            {
                btn.Background = Brushes.Transparent;
                btn.Foreground = new SolidColorBrush(p.TextPrimary);
                btn.FontWeight = FontWeight.Normal;
            }
        }
    }

    private async Task LoadAiChatAsync()
    {
        var history = await AppServices.AiAdvisor.GetHistoryAsync();
        var p = AppServices.Theme.Palette;

        AiMessagesList.ItemsSource = history.Select(m =>
        {
            var isUser = m.Role == "user";
            return new
            {
                m.Content,
                HasHeader = !isUser,
                Header = "AI ANALYSIS (FROM YOUR DB)",
                HeaderBrush = new SolidColorBrush(p.Accent),
                BubbleBg = new SolidColorBrush(isUser ? p.Accent : p.CardBg),
                BubbleBorder = new SolidColorBrush(isUser ? p.Accent : p.Border),
                TextBrush = isUser ? (IBrush)Brushes.White : new SolidColorBrush(p.TextPrimary),
                HasAction = !string.IsNullOrWhiteSpace(m.ActionTarget),
                ActionTarget = m.ActionTarget ?? string.Empty,
                ActionLabel = m.ActionLabel ?? string.Empty
            };
        }).ToList();

        AiChatScroll.ScrollToEnd();
    }

    private async void BtnAskAi_Click(object? sender, RoutedEventArgs e)
    {
        await SendAiPromptAsync(TxtAiInput.Text);
    }

    private async void TxtAiInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await SendAiPromptAsync(TxtAiInput.Text);
    }

    private async void BtnQuickPrompt_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Content: string prompt })
            await SendAiPromptAsync(prompt);
    }

    private async Task SendAiPromptAsync(string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt)) return;
        TxtAiInput.Text = string.Empty;
        await AppServices.AiAdvisor.AskAsync(prompt);
        await LoadAiChatAsync();
    }

    private void BtnAiAction_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string target } && !string.IsNullOrWhiteSpace(target))
            Navigate(target);
    }

    private void UpdateThemeButtonText()
    {
        BtnToggleTheme.Content = AppServices.Theme.CurrentTheme == "Light"
            ? "Switch to Dark Mode"
            : "Switch to Light Mode";
        HighlightActiveNav();
    }

    private async void OnThemeUpdated()
    {
        UpdateThemeButtonText();
        await LoadAiChatAsync();
        if (_pages["Dashboard"] is DashboardView dash)
            dash.RedrawCharts();
    }

    private async void BtnToggleTheme_Click(object? sender, RoutedEventArgs e)
    {
        await AppServices.Theme.ToggleAsync();
        OnThemeUpdated();
    }

    private void BtnSignOut_Click(object? sender, RoutedEventArgs e)
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            App.ShowLogin(desktop);
            Close();
        }
    }
}
