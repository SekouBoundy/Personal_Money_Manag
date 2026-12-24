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

public partial class RecurringView : UserControl, IAsyncLoadable
{
    private List<RecurringTransaction> _rows = new();

    public RecurringView()
    {
        InitializeComponent();
        DtpStart.SelectedDate = DateTimeOffset.Now;
    }

    public async Task LoadDataAsync()
    {
        await using var db = AppDbContext.Create();
        var accs = await db.Accounts.Where(a => !a.IsArchived).OrderBy(a => a.Name).ToListAsync();
        CmbAccount.ItemsSource = accs;
        if (accs.Count > 0 && CmbAccount.SelectedIndex < 0) CmbAccount.SelectedIndex = 0;

        var cats = await db.Categories.OrderBy(c => c.Type).ThenBy(c => c.Name).ToListAsync();
        CmbCategory.ItemsSource = cats;
        if (cats.Count > 0 && CmbCategory.SelectedIndex < 0) CmbCategory.SelectedIndex = 0;

        var curs = await db.Currencies.OrderByDescending(c => c.IsBase).ThenBy(c => c.Code).ToListAsync();
        CmbCurrency.ItemsSource = curs;
        if (curs.Count > 0 && CmbCurrency.SelectedIndex < 0) CmbCurrency.SelectedIndex = 0;

        _rows = await db.RecurringTransactions.Include(r => r.Account).Include(r => r.Category).OrderBy(r => r.NextDueDate).ToListAsync();
        GridRules.ItemsSource = _rows.Select(r => new
        {
            r.Title,
            r.Type,
            Amount = $"{r.Amount:N2} {r.CurrencyCode}",
            r.Frequency,
            NextDue = r.NextDueDate.ToString("yyyy-MM-dd"),
            Account = r.Account?.Name ?? "",
            Category = r.Category?.Name ?? "",
            Active = r.IsActive ? "Yes" : "Paused"
        }).ToList();
    }

    private async void BtnAdd_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtTitle.Text) ||
            CmbAccount.SelectedItem is not Account acc ||
            CmbCategory.SelectedItem is not Category cat ||
            !decimal.TryParse(TxtAmount.Text, out var amount) || amount <= 0)
        {
            LblStatus.Text = "Fill title, account, category, and positive amount.";
            return;
        }

        var type = (CmbType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Expense";
        var freq = (CmbFreq.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Monthly";
        var currency = (CmbCurrency.SelectedItem as Currency)?.Code ?? "USD";
        var startDate = (DtpStart.SelectedDate ?? DateTimeOffset.Now).Date;

        await using var db = AppDbContext.Create();
        db.RecurringTransactions.Add(new RecurringTransaction
        {
            Title = TxtTitle.Text.Trim(),
            Type = type,
            Amount = amount,
            CurrencyCode = currency,
            AccountId = acc.Id,
            CategoryId = cat.Id,
            Frequency = freq,
            StartDate = startDate,
            NextDueDate = startDate,
            IsActive = true
        });
        await db.SaveChangesAsync();
        TxtTitle.Text = string.Empty;
        TxtAmount.Text = string.Empty;
        LblStatus.Text = "Recurring rule added.";
        await LoadDataAsync();
    }

    private async void BtnRunDue_Click(object? sender, RoutedEventArgs e)
    {
        var count = await AppServices.Recurring.ProcessDueRecurringAsync();
        LblStatus.Text = count > 0 ? $"Generated {count} transaction(s)." : "No recurring transactions are due.";
        await LoadDataAsync();
    }

    private async void BtnToggle_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridRules.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count) return;

        await using var db = AppDbContext.Create();
        var entity = await db.RecurringTransactions.FindAsync(_rows[idx].Id);
        if (entity is not null)
        {
            entity.IsActive = !entity.IsActive;
            await db.SaveChangesAsync();
            await LoadDataAsync();
        }
    }

    private async void BtnDelete_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridRules.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count) return;

        await using var db = AppDbContext.Create();
        var entity = await db.RecurringTransactions.FindAsync(_rows[idx].Id);
        if (entity is not null)
        {
            db.RecurringTransactions.Remove(entity);
            await db.SaveChangesAsync();
            LblStatus.Text = "Rule deleted.";
            await LoadDataAsync();
        }
    }
}
