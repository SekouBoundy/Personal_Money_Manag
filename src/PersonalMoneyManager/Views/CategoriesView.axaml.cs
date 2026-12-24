using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Views;

public partial class CategoriesView : UserControl, IAsyncLoadable
{
    private List<Category> _rows = new();

    public CategoriesView() => InitializeComponent();

    public async Task LoadDataAsync()
    {
        await using var db = AppDbContext.Create();
        _rows = await db.Categories.OrderBy(c => c.Type).ThenBy(c => c.Name).ToListAsync();
        GridCategories.ItemsSource = _rows.Select(c => new
        {
            c.Id,
            c.Name,
            c.Type,
            Color = c.ColorHex,
            Default = c.IsDefault ? "Yes" : "No"
        }).ToList();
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

    private async void BtnDelete_Click(object? sender, RoutedEventArgs e)
    {
        var idx = GridCategories.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count) return;

        await using var db = AppDbContext.Create();
        var entity = await db.Categories.FindAsync(_rows[idx].Id);
        if (entity is not null)
        {
            db.Categories.Remove(entity);
            await db.SaveChangesAsync();
            LblStatus.Text = "Category deleted.";
            await LoadDataAsync();
        }
    }
}
