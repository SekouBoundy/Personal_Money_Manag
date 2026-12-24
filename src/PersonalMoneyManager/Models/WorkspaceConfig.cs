namespace PersonalMoneyManager.Models;

public class WorkspaceConfig
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public bool ShowInvoicesAR { get; set; } = true;
    public bool ShowVendorBillsAP { get; set; } = true;
    public bool ShowInventoryCogs { get; set; } = false;
    public bool ShowAiAdvisor { get; set; } = true;
    public bool ShowTaxVatCard { get; set; } = true;
    public bool ShowOverdueAlertsCard { get; set; } = true;
}
