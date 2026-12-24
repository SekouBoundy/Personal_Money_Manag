using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Services;

public class WorkspaceService
{
    public CompanyProfile Company { get; private set; } = new();
    public WorkspaceConfig Config { get; private set; } = new();

    public event Action? WorkspaceChanged;

    public async Task LoadAsync()
    {
        await using var db = AppDbContext.Create();
        Company = await db.CompanyProfiles.FirstOrDefaultAsync() ?? new CompanyProfile();
        Config = await db.WorkspaceConfigs.FirstOrDefaultAsync(c => c.CompanyId == Company.Id)
                 ?? new WorkspaceConfig { CompanyId = Company.Id };
    }

    public async Task SaveCompanyAndConfigAsync(CompanyProfile profile, WorkspaceConfig config)
    {
        await using var db = AppDbContext.Create();
        var existingCompany = await db.CompanyProfiles.FirstOrDefaultAsync();
        if (existingCompany is null)
        {
            profile.IsOnboarded = true;
            db.CompanyProfiles.Add(profile);
            await db.SaveChangesAsync();
            Company = profile;
        }
        else
        {
            existingCompany.Name = profile.Name;
            existingCompany.BusinessType = profile.BusinessType;
            existingCompany.BaseCurrency = profile.BaseCurrency;
            existingCompany.DefaultTaxRate = profile.DefaultTaxRate;
            existingCompany.Email = profile.Email;
            existingCompany.IsOnboarded = true;
            await db.SaveChangesAsync();
            Company = existingCompany;
        }

        var existingCfg = await db.WorkspaceConfigs.FirstOrDefaultAsync(c => c.CompanyId == Company.Id);
        if (existingCfg is null)
        {
            config.CompanyId = Company.Id;
            db.WorkspaceConfigs.Add(config);
            await db.SaveChangesAsync();
            Config = config;
        }
        else
        {
            existingCfg.ShowInvoicesAR = config.ShowInvoicesAR;
            existingCfg.ShowVendorBillsAP = config.ShowVendorBillsAP;
            existingCfg.ShowInventoryCogs = config.ShowInventoryCogs;
            existingCfg.ShowAiAdvisor = config.ShowAiAdvisor;
            existingCfg.ShowTaxVatCard = config.ShowTaxVatCard;
            existingCfg.ShowOverdueAlertsCard = config.ShowOverdueAlertsCard;
            await db.SaveChangesAsync();
            Config = existingCfg;
        }

        WorkspaceChanged?.Invoke();
    }

    public WorkspaceConfig GetPresetDefaults(string businessType) => businessType switch
    {
        "Retail" => new WorkspaceConfig
        {
            ShowInvoicesAR = true,
            ShowVendorBillsAP = true,
            ShowInventoryCogs = true,
            ShowAiAdvisor = true,
            ShowTaxVatCard = true,
            ShowOverdueAlertsCard = true
        },
        "Freelance" => new WorkspaceConfig
        {
            ShowInvoicesAR = true,
            ShowVendorBillsAP = false,
            ShowInventoryCogs = false,
            ShowAiAdvisor = true,
            ShowTaxVatCard = true,
            ShowOverdueAlertsCard = true
        },
        _ => new WorkspaceConfig
        {
            ShowInvoicesAR = true,
            ShowVendorBillsAP = true,
            ShowInventoryCogs = false,
            ShowAiAdvisor = true,
            ShowTaxVatCard = true,
            ShowOverdueAlertsCard = true
        }
    };
}
