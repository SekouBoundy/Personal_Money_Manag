namespace PersonalMoneyManager.Services;

public static class AppServices
{
    public static CurrencyService Currency { get; } = new();
    public static FinanceService Finance { get; } = new();
    public static RecurringService Recurring { get; } = new();
    public static CsvExcelService CsvExcel { get; } = new();
    public static SecurityService Security { get; } = new();
    public static ThemeService Theme { get; } = new();
    public static WorkspaceService Workspace { get; } = new();
    public static AiAdvisorService AiAdvisor { get; } = new();
}
