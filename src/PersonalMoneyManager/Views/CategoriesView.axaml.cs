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

public partial class CategoriesView : UserControl, IAsyncLoadable
{
    private List<Category> _rows = new();

    public CategoriesView() => InitializeComponent();

    public async Task LoadDataAsync()
    {
        await using var db = AppDbContext.Create();
        _rows = await db.Categories.OrderBy(c => c.Type).ThenBy(c => c.Name).ToListAsync();
        var fallback = AppServices.Theme.Palette.Accent;

        var expenses = _rows.Where(c => c.Type == "Expense").Select(c => new
        {
            c.Id,
            c.Name,
            ColorBrush = new SolidColorBrush(Color.TryParse(c.ColorHex, out var col) ? col : fallback)
        }).ToList();

        var incomes = _rows.Where(c => c.Type == "Income").Select(c => new
        {
            c.Id,
            c.Name,
            ColorBrush = new SolidColorBrush(Color.TryParse(c.ColorHex, out var col) ? col : fallback)
        }).ToList();

        ExpenseList.ItemsSource = expenses;
        IncomeList.ItemsSource = incomes;
        LblExpenseCount.Text = $"{expenses.Count} ACTIVE";
        LblIncomeCount.Text = $"{incomes.Count} ACTIVE";
    }

    private async void BtnAdd_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtName.Text))
        {
            LblStatus.Text = "Enter a category name.";
            return;
        }
        var type = (CmbType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Expense";
        var color = (CmbColor.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "#6366F1";

        await using var db = AppDbContext.Create();
        db.Categories.Add(new Category { Name = TxtName.Text.Trim(), Type = type, ColorHex = color });
        await db.SaveChangesAsync();
        TxtName.Text = string.Empty;
        LblStatus.Text = "Category added.";
        await LoadDataAsync();
    }

    private async void BtnDeleteItem_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int id }) return;

        await using var db = AppDbContext.Create();
        var entity = await db.Categories.FindAsync(id);
        if (entity is not null)
        {
            db.Categories.Remove(entity);
            await db.SaveChangesAsync();
            LblStatus.Text = "Category deleted.";
            await LoadDataAsync();
        }
    }
}
