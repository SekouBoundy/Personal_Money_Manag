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
    private bool _isSidebarCollapsed;
    private bool _isAiCollapsed;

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

    private void BtnToggleSidebar_Click(object? sender, RoutedEventArgs e)
    {
        _isSidebarCollapsed = !_isSidebarCollapsed;
        LeftSidebar.Classes.Set("collapsed", _isSidebarCollapsed);
        LeftSidebar.Width = _isSidebarCollapsed ? 66 : 225;
        BtnToggleSidebar.Content = _isSidebarCollapsed ? "›" : "‹";
        ToolTip.SetTip(BtnToggleSidebar, _isSidebarCollapsed ? "Expand sidebar" : "Collapse sidebar");
    }

    private void BtnToggleAiPanel_Click(object? sender, RoutedEventArgs e)
    {
        _isAiCollapsed = !_isAiCollapsed;
        AiExpandedContent.IsVisible = !_isAiCollapsed;
        AiCollapsedRail.IsVisible = _isAiCollapsed;
        AiPanel.Width = _isAiCollapsed ? 60 : 295;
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
        var activeBg = Color.FromArgb(26, p.Accent.R, p.Accent.G, p.Accent.B);
        foreach (var (key, btn) in _navButtons)
        {
            if (key == _activeKey)
            {
                btn.Background = new SolidColorBrush(activeBg);
                btn.Foreground = new SolidColorBrush(p.Accent);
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

    private async Task LoadAiChatAsync()
    {
        var history = await AppServices.AiAdvisor.GetHistoryAsync();

        AiMessagesList.ItemsSource = history.Select(m =>
        {
            var isUser = m.Role == "user";
            return new
            {
                m.Content,
                HasHeader = !isUser,
                Header = "AI ANALYSIS (FROM YOUR DB)",
                BubbleBg = new SolidColorBrush(Color.Parse(isUser ? "#1E293B" : "#131C31")),
                BubbleBorder = new SolidColorBrush(Color.Parse(isUser ? "#334155" : "#27354F")),
                HasAction = !string.IsNullOrWhiteSpace(m.ActionTarget),
                ActionTarget = m.ActionTarget ?? string.Empty,
                ActionLabel = m.ActionLabel ?? string.Empty
            };
        }).ToList();

        AiChatScroll.ScrollToEnd();
    }

    private async void BtnAskAi_Click(object? sender, RoutedEventArgs e) => await SendAiPromptAsync(TxtAiInput.Text);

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
        LblToggleTheme.Text = AppServices.Theme.CurrentTheme == "Light"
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
