using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Views;

public partial class GoalsDebtsView : UserControl, IAsyncLoadable
{
    private List<SavingsGoal> _goals = new();
    private List<Debt> _debts = new();

    public GoalsDebtsView() => InitializeComponent();

    public async Task LoadDataAsync()
    {
        await using var db = AppDbContext.Create();
        var curs = await db.Currencies.OrderByDescending(c => c.IsBase).ThenBy(c => c.Code).ToListAsync();
        CmbGoalCur.ItemsSource = curs.ToList();
        CmbDebtCur.ItemsSource = curs.ToList();
        if (curs.Count > 0)
        {
            if (CmbGoalCur.SelectedIndex < 0) CmbGoalCur.SelectedIndex = 0;
            if (CmbDebtCur.SelectedIndex < 0) CmbDebtCur.SelectedIndex = 0;
        }

        _goals = await db.SavingsGoals.OrderBy(g => g.IsCompleted).ThenBy(g => g.Name).ToListAsync();
        GridGoals.ItemsSource = _goals.Select(g => new
        {
            g.Name,
            Saved = $"{g.CurrentAmount:N2} {g.CurrencyCode}",
            Target = $"{g.TargetAmount:N2} {g.CurrencyCode}",
            Progress = g.TargetAmount > 0 ? $"{(double)(g.CurrentAmount / g.TargetAmount) * 100:0}%" : "0%",
            Status = g.IsCompleted ? "Completed" : "Active"
        }).ToList();

        _debts = await db.Debts.OrderBy(d => d.IsSettled).ThenBy(d => d.PersonName).ToListAsync();
        GridDebts.ItemsSource = _debts.Select(d => new
        {
            d.PersonName,
            d.Direction,
            Paid = $"{d.PaidAmount:N2} {d.CurrencyCode}",
            Total = $"{d.TotalAmount:N2} {d.CurrencyCode}",
            Remaining = $"{Math.Max(0, d.TotalAmount - d.PaidAmount):N2} {d.CurrencyCode}",
            Status = d.IsSettled ? "Settled" : "Open"
        }).ToList();
    }

    private async void BtnAddGoal_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtGoalName.Text) || !decimal.TryParse(TxtGoalTarget.Text, out var target) || target <= 0)
        {
            LblStatus.Text = "Enter a valid goal name and target.";
            return;
        }
        decimal.TryParse(TxtGoalCurrent.Text, out var current);
        var cur = (CmbGoalCur.SelectedItem as Currency)?.Code ?? "USD";

        await using var db = AppDbContext.Create();
        db.SavingsGoals.Add(new SavingsGoal
        {
            Name = TxtGoalName.Text.Trim(),
            TargetAmount = target,
            CurrentAmount = Math.Max(0, current),
            CurrencyCode = cur,
            IsCompleted = current >= target
        });
        await db.SaveChangesAsync();
        TxtGoalName.Text = string.Empty;
        TxtGoalTarget.Text = string.Empty;
        TxtGoalCurrent.Text = "0";
        LblStatus.Text = "Goal added.";
        await LoadDataAsync();
    }

    private async void BtnContribute_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridGoals.SelectedIndex;
        if (idx < 0 || idx >= _goals.Count || !decimal.TryParse(TxtQuickAmount.Text, out var amt) || amt <= 0) return;

        await using var db = AppDbContext.Create();
        var entity = await db.SavingsGoals.FindAsync(_goals[idx].Id);
        if (entity is not null)
        {
            entity.CurrentAmount += amt;
            if (entity.CurrentAmount >= entity.TargetAmount) entity.IsCompleted = true;
            await db.SaveChangesAsync();
            LblStatus.Text = $"Added {amt:N2} to '{entity.Name}'.";
            await LoadDataAsync();
        }
    }

    private async void BtnDeleteGoal_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridGoals.SelectedIndex;
        if (idx < 0 || idx >= _goals.Count) return;

        await using var db = AppDbContext.Create();
        var entity = await db.SavingsGoals.FindAsync(_goals[idx].Id);
        if (entity is not null) { db.SavingsGoals.Remove(entity); await db.SaveChangesAsync(); await LoadDataAsync(); }
    }

    private async void BtnAddDebt_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtDebtPerson.Text) || !decimal.TryParse(TxtDebtTotal.Text, out var total) || total <= 0)
        {
            LblStatus.Text = "Enter a valid person name and total amount.";
            return;
        }
        var dir = (CmbDebtDir.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "OwedByMe";
        var cur = (CmbDebtCur.SelectedItem as Currency)?.Code ?? "USD";

        await using var db = AppDbContext.Create();
        db.Debts.Add(new Debt
        {
            PersonName = TxtDebtPerson.Text.Trim(),
            Direction = dir,
            TotalAmount = total,
            CurrencyCode = cur
        });
        await db.SaveChangesAsync();
        TxtDebtPerson.Text = string.Empty;
        TxtDebtTotal.Text = string.Empty;
        LblStatus.Text = "Debt record added.";
        await LoadDataAsync();
    }

    private async void BtnPayDebt_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridDebts.SelectedIndex;
        if (idx < 0 || idx >= _debts.Count || !decimal.TryParse(TxtQuickAmount.Text, out var amt) || amt <= 0) return;

        await using var db = AppDbContext.Create();
        var entity = await db.Debts.FindAsync(_debts[idx].Id);
        if (entity is not null)
        {
            entity.PaidAmount = Math.Min(entity.TotalAmount, entity.PaidAmount + amt);
            if (entity.PaidAmount >= entity.TotalAmount) entity.IsSettled = true;
            await db.SaveChangesAsync();
            LblStatus.Text = $"Recorded payment of {amt:N2} for '{entity.PersonName}'.";
            await LoadDataAsync();
        }
    }

    private async void BtnDeleteDebt_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridDebts.SelectedIndex;
        if (idx < 0 || idx >= _debts.Count) return;

        await using var db = AppDbContext.Create();
        var entity = await db.Debts.FindAsync(_debts[idx].Id);
        if (entity is not null) { db.Debts.Remove(entity); await db.SaveChangesAsync(); await LoadDataAsync(); }
    }
}
