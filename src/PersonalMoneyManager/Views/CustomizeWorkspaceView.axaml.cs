using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using PersonalMoneyManager.Models;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class CustomizeWorkspaceView : UserControl, IAsyncLoadable
{
    public CustomizeWorkspaceView() => InitializeComponent();

    public Task LoadDataAsync()
    {
        var company = AppServices.Workspace.Company;
        var cfg = AppServices.Workspace.Config;

        SwInvoicesAR.IsChecked = cfg.ShowInvoicesAR;
        SwVendorBills.IsChecked = cfg.ShowVendorBillsAP;
        SwInventory.IsChecked = cfg.ShowInventoryCogs;
        SwAiAdvisor.IsChecked = cfg.ShowAiAdvisor;
        SwTaxVat.IsChecked = cfg.ShowTaxVatCard;
        SwOverdue.IsChecked = cfg.ShowOverdueAlertsCard;

        CmbPreset.SelectedIndex = company.BusinessType switch
        {
            "General" => 0,
            "Retail" => 1,
            "Agency" => 2,
            "Freelance" => 3,
            _ => 4
        };

        return Task.CompletedTask;
    }

    private async void BtnSave_Click(object? sender, RoutedEventArgs e)
    {
        var company = AppServices.Workspace.Company;
        company.BusinessType = (CmbPreset.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Agency";

        var cfg = new WorkspaceConfig
        {
            ShowInvoicesAR = SwInvoicesAR.IsChecked ?? true,
            ShowVendorBillsAP = SwVendorBills.IsChecked ?? true,
            ShowInventoryCogs = SwInventory.IsChecked ?? false,
            ShowAiAdvisor = SwAiAdvisor.IsChecked ?? true,
            ShowTaxVatCard = SwTaxVat.IsChecked ?? true,
            ShowOverdueAlertsCard = SwOverdue.IsChecked ?? true
        };

        await AppServices.Workspace.SaveCompanyAndConfigAsync(company, cfg);
        LblStatus.Text = "Workspace layout saved and applied.";
    }
}
