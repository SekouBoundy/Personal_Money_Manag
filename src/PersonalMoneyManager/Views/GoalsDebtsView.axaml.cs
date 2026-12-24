using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;
using PersonalMoneyManager.Services;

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

        var p = AppServices.Theme.Palette;

        _goals = await db.SavingsGoals.OrderBy(g => g.IsCompleted).ThenBy(g => g.Name).ToListAsync();
        GoalsList.ItemsSource = _goals.Select(g =>
        {
            var pct = g.TargetAmount > 0 ? (double)(g.CurrentAmount / g.TargetAmount) * 100.0 : 0;
            return new
            {
                g.Id,
                g.Name,
                AmountText = $"{g.CurrentAmount:N0} / {g.TargetAmount:N0} {g.CurrencyCode} ({pct:0}%)",
                PercentClamped = Math.Clamp(pct, 0, 100)
            };
        }).ToList();

        _debts = await db.Debts.OrderBy(d => d.IsSettled).ThenBy(d => d.PersonName).ToListAsync();
        DebtsList.ItemsSource = _debts.Select(d =>
        {
            var remaining = Math.Max(0, d.TotalAmount - d.PaidAmount);
            var isOwedToMe = d.Direction == "OwedToMe";
            var sign = isOwedToMe ? "+" : "-";
            return new
            {
                d.Id,
                Title = $"{d.PersonName} ({(isOwedToMe ? "Lent" : "Owed")})",
                Subtitle = $"Paid {d.PaidAmount:N2} of {d.TotalAmount:N2} {d.CurrencyCode} • {(d.IsSettled ? "Settled" : "Open")}",
                RemainingText = $"{sign}{remaining:N2} {d.CurrencyCode}",
                AmountBrush = new SolidColorBrush(isOwedToMe ? p.Income : p.Expense)
            };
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

    private async void BtnContributeItem_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int id }) return;
        if (!decimal.TryParse(TxtQuickAmount.Text, out var amt) || amt <= 0)
        {
            LblStatus.Text = "Enter a positive Quick Contribution amount at the top right.";
            return;
        }

        await using var db = AppDbContext.Create();
        var entity = await db.SavingsGoals.FindAsync(id);
        if (entity is not null)
        {
            entity.CurrentAmount += amt;
            if (entity.CurrentAmount >= entity.TargetAmount) entity.IsCompleted = true;
            await db.SaveChangesAsync();
            LblStatus.Text = $"Added {amt:N2} to '{entity.Name}'.";
            await LoadDataAsync();
        }
    }

    private async void BtnDeleteGoalItem_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int id }) return;
        await using var db = AppDbContext.Create();
        var entity = await db.SavingsGoals.FindAsync(id);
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

    private async void BtnPayDebtItem_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int id }) return;
        if (!decimal.TryParse(TxtQuickAmount.Text, out var amt) || amt <= 0)
        {
            LblStatus.Text = "Enter a positive Quick Payment amount at the top right.";
            return;
        }

        await using var db = AppDbContext.Create();
        var entity = await db.Debts.FindAsync(id);
        if (entity is not null)
        {
            entity.PaidAmount = Math.Min(entity.TotalAmount, entity.PaidAmount + amt);
            if (entity.PaidAmount >= entity.TotalAmount) entity.IsSettled = true;
            await db.SaveChangesAsync();
            LblStatus.Text = $"Recorded payment of {amt:N2} for '{entity.PersonName}'.";
            await LoadDataAsync();
        }
    }

    private async void BtnDeleteDebtItem_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int id }) return;
        await using var db = AppDbContext.Create();
        var entity = await db.Debts.FindAsync(id);
        if (entity is not null) { db.Debts.Remove(entity); await db.SaveChangesAsync(); await LoadDataAsync(); }
    }
}
