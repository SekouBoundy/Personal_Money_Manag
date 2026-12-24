using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class InvoicesView : UserControl, IAsyncLoadable
{
    private List<Invoice> _rows = new();

    public InvoicesView()
    {
        InitializeComponent();
        DtpDue.SelectedDate = DateTimeOffset.Now.AddDays(14);
    }

    public async Task LoadDataAsync()
    {
        var curs = await AppServices.Currency.GetAllAsync();
        CmbCurrency.ItemsSource = curs;
        if (curs.Count > 0 && CmbCurrency.SelectedIndex < 0) CmbCurrency.SelectedIndex = 0;

        await using var db = AppDbContext.Create();
        _rows = await db.Invoices.OrderBy(i => i.Status == "Paid").ThenBy(i => i.DueDate).ToListAsync();

        var totalAR = _rows.Where(i => i.Direction == "Receivable" && i.Status != "Paid").Sum(i => i.Amount);
        var overdueAR = _rows.Where(i => i.Direction == "Receivable" && i.Status == "Overdue").Sum(i => i.Amount);
        var totalAP = _rows.Where(i => i.Direction == "Payable" && i.Status != "Paid").Sum(i => i.Amount);

        LblTotalAR.Text = $"${totalAR:N2}";
        LblOverdueAR.Text = $"${overdueAR:N2}";
        LblTotalAP.Text = $"${totalAP:N2}";

        GridInvoices.ItemsSource = _rows.Select(i => new
        {
            INVOICE_NO = i.InvoiceNumber,
            DIRECTION = i.Direction,
            CLIENT_VENDOR = i.PartyName,
            DUE_DATE = i.DueDate.ToString("MMM dd, yyyy"),
            STATUS = i.Status,
            AMOUNT = $"{(i.Direction == "Payable" ? "-" : "")}${i.Amount:N2} {i.CurrencyCode}"
        }).ToList();
    }

    private void BtnNewInvoice_Click(object? sender, RoutedEventArgs e)
    {
        LblFormTitle.Text = "Create Client Invoice (A/R)";
        CmbDirection.SelectedIndex = 0;
        TxtNumber.Text = $"INV-{1049 + _rows.Count}";
        AddCard.IsVisible = true;
        TxtParty.Focus();
    }

    private void BtnNewBill_Click(object? sender, RoutedEventArgs e)
    {
        LblFormTitle.Text = "Record Vendor Bill (A/P)";
        CmbDirection.SelectedIndex = 1;
        TxtNumber.Text = $"BILL-{310 + _rows.Count}";
        AddCard.IsVisible = true;
        TxtParty.Focus();
    }

    private async void BtnSave_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtNumber.Text) || string.IsNullOrWhiteSpace(TxtParty.Text) || !decimal.TryParse(TxtAmount.Text, out var amount) || amount <= 0)
        {
            LblStatus.Text = "Enter invoice #, client/vendor name, and positive amount.";
            return;
        }

        var dir = (CmbDirection.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Receivable";
        var due = (DtpDue.SelectedDate ?? DateTimeOffset.Now.AddDays(14)).Date;
        var status = due < DateTime.Today ? "Overdue" : (due <= DateTime.Today.AddDays(7) ? "Due Soon" : "Pending");

        await using var db = AppDbContext.Create();
        db.Invoices.Add(new Invoice
        {
            InvoiceNumber = TxtNumber.Text.Trim(),
            Direction = dir,
            PartyName = TxtParty.Text.Trim(),
            Amount = amount,
            CurrencyCode = (CmbCurrency.SelectedItem as Currency)?.Code ?? "USD",
            DueDate = due,
            Status = status
        });
        await db.SaveChangesAsync();

        TxtParty.Text = string.Empty;
        TxtAmount.Text = string.Empty;
        AddCard.IsVisible = false;
        LblStatus.Text = "Saved.";
        await LoadDataAsync();
    }

    private async void BtnMarkPaid_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridInvoices.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count) return;

        await using var db = AppDbContext.Create();
        var entity = await db.Invoices.FindAsync(_rows[idx].Id);
        if (entity is not null)
        {
            entity.Status = "Paid";
            await db.SaveChangesAsync();
            await LoadDataAsync();
        }
    }

    private async void BtnDelete_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridInvoices.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count) return;

        await using var db = AppDbContext.Create();
        var entity = await db.Invoices.FindAsync(_rows[idx].Id);
        if (entity is not null)
        {
            db.Invoices.Remove(entity);
            await db.SaveChangesAsync();
            await LoadDataAsync();
        }
    }
}
