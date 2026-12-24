using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public partial class ImportExportView : UserControl, IAsyncLoadable
{
    public ImportExportView()
    {
        InitializeComponent();
        TxtExportFolder.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
    }

    public async Task LoadDataAsync()
    {
        await using var db = AppDbContext.Create();
        var accs = await db.Accounts.Where(a => !a.IsArchived).OrderBy(a => a.Name).ToListAsync();
        CmbAccount.ItemsSource = accs;
        if (accs.Count > 0 && CmbAccount.SelectedIndex < 0) CmbAccount.SelectedIndex = 0;
    }

    private async void BtnBrowseFolder_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;
        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Export Folder",
            AllowMultiple = false
        });
        if (folders.Count > 0)
            TxtExportFolder.Text = folders[0].Path.LocalPath;
    }

    private async void BtnBrowseFile_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;
        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select CSV or Excel File",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("CSV or Excel") { Patterns = new[] { "*.csv", "*.xlsx" } },
                FilePickerFileTypes.All
            }
        });
        if (files.Count > 0)
            TxtImportFile.Text = files[0].Path.LocalPath;
    }

    private async void BtnExportCsv_Click(object? sender, RoutedEventArgs e)
    {
        var folder = TxtExportFolder.Text?.Trim();
        if (string.IsNullOrWhiteSpace(folder)) return;
        var path = Path.Combine(folder, $"transactions_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        var count = await AppServices.CsvExcel.ExportCsvAsync(path);
        LblStatus.Text = $"Exported {count} transaction(s) to {path}";
    }

    private async void BtnExportExcel_Click(object? sender, RoutedEventArgs e)
    {
        var folder = TxtExportFolder.Text?.Trim();
        if (string.IsNullOrWhiteSpace(folder)) return;
        var path = Path.Combine(folder, $"transactions_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        var count = await AppServices.CsvExcel.ExportExcelAsync(path);
        LblStatus.Text = $"Exported {count} transaction(s) to {path}";
    }

    private async void BtnImport_Click(object? sender, RoutedEventArgs e)
    {
        var file = TxtImportFile.Text?.Trim();
        if (string.IsNullOrWhiteSpace(file) || !File.Exists(file) || CmbAccount.SelectedItem is not Account acc)
        {
            LblStatus.Text = "Select a valid file and default account.";
            return;
        }
        var ext = Path.GetExtension(file).ToLowerInvariant();
        var count = ext == ".xlsx"
            ? await AppServices.CsvExcel.ImportExcelAsync(file, acc.Id)
            : await AppServices.CsvExcel.ImportCsvAsync(file, acc.Id);
        LblStatus.Text = $"Imported {count} transaction(s).";
    }
}
