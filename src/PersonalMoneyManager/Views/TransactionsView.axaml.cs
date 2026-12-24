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

public partial class TransactionsView : UserControl, IAsyncLoadable
{
    private List<Category> _categories = new();
    private List<Transaction> _rows = new();
    private bool _isLoaded;

    public TransactionsView()
    {
        InitializeComponent();
        DtpDate.SelectedDate = DateTimeOffset.Now;
    }

    public async Task LoadDataAsync()
    {
        await using var db = AppDbContext.Create();
        var accs = await db.Accounts.Where(a => !a.IsArchived).OrderBy(a => a.Name).ToListAsync();
        CmbAccount.ItemsSource = accs.ToList();
        CmbToAccount.ItemsSource = accs.ToList();
        if (accs.Count > 0)
        {
            if (CmbAccount.SelectedIndex < 0) CmbAccount.SelectedIndex = 0;
            if (CmbToAccount.SelectedIndex < 0) CmbToAccount.SelectedIndex = accs.Count > 1 ? 1 : 0;
        }

        var curs = await db.Currencies.OrderByDescending(c => c.IsBase).ThenBy(c => c.Code).ToListAsync();
        CmbCurrency.ItemsSource = curs;
        if (curs.Count > 0 && CmbCurrency.SelectedIndex < 0) CmbCurrency.SelectedIndex = 0;

        _categories = await db.Categories.OrderBy(c => c.Name).ToListAsync();
        RefreshCategories();

        _isLoaded = true;
        await LoadGridOnlyAsync();
    }

    private void BtnToggleAdd_Click(object? sender, RoutedEventArgs e)
    {
        AddCard.IsVisible = !AddCard.IsVisible;
        if (AddCard.IsVisible) TxtAmount.Focus();
    }

    private void CmbType_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (CmbCategory is null || CmbToAccount is null) return;
        var type = (CmbType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Expense";
        var isTransfer = type == "Transfer";
        CmbCategory.IsVisible = !isTransfer;
        CmbToAccount.IsVisible = isTransfer;
        RefreshCategories();
    }

    private void RefreshCategories()
    {
        var type = (CmbType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Expense";
        var filtered = _categories.Where(c => c.Type == type).ToList();
        CmbCategory.ItemsSource = filtered;
        if (filtered.Count > 0) CmbCategory.SelectedIndex = 0;
    }

    private async void Filter_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (_isLoaded) await LoadGridOnlyAsync();
    }

    private async void TxtSearch_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_isLoaded) await LoadGridOnlyAsync();
    }

    private async Task LoadGridOnlyAsync()
    {
        await using var db = AppDbContext.Create();
        var query = db.Transactions
            .Include(t => t.Account)
            .Include(t => t.Category)
            .Include(t => t.ToAccount)
            .AsQueryable();

        var filter = (CmbFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All";
        if (filter != "All") query = query.Where(t => t.Type == filter);

        if (!string.IsNullOrWhiteSpace(TxtSearch.Text))
        {
            var term = TxtSearch.Text.Trim().ToLower();
            query = query.Where(t => t.Description.ToLower().Contains(term) || (t.Category != null && t.Category.Name.ToLower().Contains(term)));
        }

        _rows = await query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id).Take(250).ToListAsync();
        GridTx.ItemsSource = _rows.Select(t => new
        {
            DATE = t.Date.ToString("MMM dd, yyyy"),
            TYPE = t.Type,
            CATEGORY = t.Type == "Transfer" ? $"-> {t.ToAccount?.Name}" : (t.Category?.Name ?? ""),
            ACCOUNT = t.Account?.Name ?? "",
            NOTES = t.Description,
            AMOUNT = $"{(t.Type == "Income" ? "+" : t.Type == "Expense" ? "-" : "")}{t.Amount:N2} {t.CurrencyCode}"
        }).ToList();
    }

    private async void BtnSave_Click(object? sender, RoutedEventArgs e)
    {
        if (CmbAccount.SelectedItem is not Account acc)
        {
            LblStatus.Text = "Create an account first in Accounts.";
            return;
        }
        if (!decimal.TryParse(TxtAmount.Text, out var amount) || amount <= 0)
        {
            LblStatus.Text = "Enter a valid positive amount.";
            return;
        }

        var type = (CmbType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Expense";
        int? toAccId = null;
        int? catId = null;
        if (type == "Transfer")
        {
            if (CmbToAccount.SelectedItem is not Account dest || dest.Id == acc.Id)
            {
                LblStatus.Text = "Select a different destination account.";
                return;
            }
            toAccId = dest.Id;
        }
        else
        {
            catId = (CmbCategory.SelectedItem as Category)?.Id;
        }

        var date = (DtpDate.SelectedDate ?? DateTimeOffset.Now).Date;
        await AppServices.Finance.AddTransactionAsync(new Transaction
        {
            Type = type,
            Amount = amount,
            CurrencyCode = (CmbCurrency.SelectedItem as Currency)?.Code ?? "USD",
            AccountId = acc.Id,
            ToAccountId = toAccId,
            CategoryId = catId,
            Date = date,
            Description = TxtDesc.Text?.Trim() ?? string.Empty,
            Notes = TxtNotes.Text?.Trim() ?? string.Empty
        });

        TxtAmount.Text = string.Empty;
        TxtDesc.Text = string.Empty;
        TxtNotes.Text = string.Empty;
        LblStatus.Text = "Transaction saved.";
        await LoadGridOnlyAsync();
    }

    private async void BtnDelete_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridTx.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count) return;
        await AppServices.Finance.DeleteTransactionAsync(_rows[idx].Id);
        LblStatus.Text = "Transaction deleted.";
        await LoadGridOnlyAsync();
    }
}
