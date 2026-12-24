using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using PersonalMoneyManager.Models;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class OnboardingWindow : Window
{
    public event Action? Completed;
    private string _selectedPreset = "Agency";

    public OnboardingWindow()
    {
        InitializeComponent();
        TxtCompanyName.Text = AppServices.Workspace.Company.Name;
        _selectedPreset = AppServices.Workspace.Company.BusinessType;
        HighlightPreset();
        UpdateModuleLabels();
    }

    private void BtnPreset_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string preset }) return;
        _selectedPreset = preset;
        var defaults = AppServices.Workspace.GetPresetDefaults(preset);
        TglInvoicesAR.IsChecked = defaults.ShowInvoicesAR;
        TglVendorBills.IsChecked = defaults.ShowVendorBillsAP;
        TglAiAdvisor.IsChecked = defaults.ShowAiAdvisor;
        TglTaxVat.IsChecked = defaults.ShowTaxVatCard;
        TglInventory.IsChecked = defaults.ShowInventoryCogs;
        HighlightPreset();
        UpdateModuleLabels();
    }

    private void ModuleToggle_Changed(object? sender, RoutedEventArgs e) => UpdateModuleLabels();

    private void UpdateModuleLabels()
    {
        SetToggleLabel(TglInvoicesAR, "Invoices & Client A/R");
        SetToggleLabel(TglVendorBills, "Vendor Bills (A/P)");
        SetToggleLabel(TglAiAdvisor, "AI Financial Advisor");
        SetToggleLabel(TglTaxVat, "Tax / VAT Reserve");
        SetToggleLabel(TglInventory, "Inventory / COGS");
    }

    private static void SetToggleLabel(ToggleButton btn, string text)
    {
        btn.Content = (btn.IsChecked == true ? "✓ " : "+ ") + text;
    }

    private void HighlightPreset()
    {
        var accent = Color.Parse("#4F46E5");
        var accentBg = Color.Parse("#EEF2FF");
        var border = Color.Parse("#E2E8F0");

        var items = new[]
        {
            (BtnPresetGeneral, ChkGeneral, "General"),
            (BtnPresetRetail, ChkRetail, "Retail"),
            (BtnPresetAgency, ChkAgency, "Agency"),
            (BtnPresetFreelance, ChkFreelance, "Freelance")
        };

        foreach (var (btn, chk, key) in items)
        {
            var isSel = key == _selectedPreset;
            btn.BorderBrush = new SolidColorBrush(isSel ? accent : border);
            btn.Background = new SolidColorBrush(isSel ? accentBg : Colors.White);
            chk.IsVisible = isSel;
        }
    }

    private void BtnBack_Click(object? sender, RoutedEventArgs e)
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            App.ShowLogin(desktop);
            Close();
        }
    }

    private async void BtnLaunch_Click(object? sender, RoutedEventArgs e)
    {
        BtnLaunch.IsEnabled = false;
        BtnLaunch.Content = "Launching...";

        try
        {
            decimal.TryParse(TxtTaxRate.Text, out var taxRate);
            var rawCur = (CmbCurrency.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "USD ($)";
            var currency = rawCur.Split(' ')[0];

            var profile = new CompanyProfile
            {
                Name = string.IsNullOrWhiteSpace(TxtCompanyName.Text) ? "Acme Studio" : TxtCompanyName.Text.Trim(),
                BusinessType = _selectedPreset,
                BaseCurrency = currency,
                DefaultTaxRate = Math.Clamp(taxRate, 0, 100),
                Email = AppServices.Workspace.Company.Email,
                IsOnboarded = true
            };

            var config = new WorkspaceConfig
            {
                ShowInvoicesAR = TglInvoicesAR.IsChecked ?? true,
                ShowVendorBillsAP = TglVendorBills.IsChecked ?? true,
                ShowAiAdvisor = TglAiAdvisor.IsChecked ?? true,
                ShowTaxVatCard = TglTaxVat.IsChecked ?? true,
                ShowInventoryCogs = TglInventory.IsChecked ?? false,
                ShowOverdueAlertsCard = true
            };

            await AppServices.Workspace.SaveCompanyAndConfigAsync(profile, config);
            Completed?.Invoke();
        }
        finally
        {
            BtnLaunch.IsEnabled = true;
            BtnLaunch.Content = "Launch My Workspace →";
        }
    }
}
