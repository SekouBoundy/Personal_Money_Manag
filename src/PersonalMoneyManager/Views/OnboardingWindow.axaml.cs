using System;
using Avalonia.Controls;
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
    }

    private void HighlightPreset()
    {
        var p = AppServices.Theme.Palette;
        var buttons = new[] { BtnPresetGeneral, BtnPresetRetail, BtnPresetAgency, BtnPresetFreelance };
        foreach (var btn in buttons)
        {
            var isSel = btn.Tag as string == _selectedPreset;
            btn.BorderBrush = new SolidColorBrush(isSel ? p.Accent : p.Border);
        }
    }

    private async void BtnLaunch_Click(object? sender, RoutedEventArgs e)
    {
        decimal.TryParse(TxtTaxRate.Text, out var taxRate);
        var currency = (CmbCurrency.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "USD";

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
}
