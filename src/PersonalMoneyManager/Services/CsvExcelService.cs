using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Services;

public class CsvExcelService
{
    public async Task<int> ExportCsvAsync(string filePath)
    {
        var transactions = await LoadTransactionsForExportAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Date,Type,Amount,Currency,Account,ToAccount,Category,Description,Notes");

        foreach (var t in transactions)
        {
            sb.AppendLine(string.Join(",",
                t.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                EscapeCsv(t.Type),
                t.Amount.ToString(CultureInfo.InvariantCulture),
                EscapeCsv(t.CurrencyCode),
                EscapeCsv(t.Account?.Name ?? ""),
                EscapeCsv(t.ToAccount?.Name ?? ""),
                EscapeCsv(t.Category?.Name ?? ""),
                EscapeCsv(t.Description),
                EscapeCsv(t.Notes)));
        }

        await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);
        return transactions.Count;
    }

    public async Task<int> ExportExcelAsync(string filePath)
    {
        var transactions = await LoadTransactionsForExportAsync();
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Transactions");

        string[] headers = ["Date", "Type", "Amount", "Currency", "Account", "ToAccount", "Category", "Description", "Notes"];
        for (int c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4F46E5");
            cell.Style.Font.FontColor = XLColor.White;
        }

        for (int i = 0; i < transactions.Count; i++)
        {
            var t = transactions[i];
            var row = i + 2;
            ws.Cell(row, 1).Value = t.Date;
            ws.Cell(row, 1).Style.DateFormat.Format = "yyyy-MM-dd";
            ws.Cell(row, 2).Value = t.Type;
            ws.Cell(row, 3).Value = t.Amount;
            ws.Cell(row, 4).Value = t.CurrencyCode;
            ws.Cell(row, 5).Value = t.Account?.Name ?? "";
            ws.Cell(row, 6).Value = t.ToAccount?.Name ?? "";
            ws.Cell(row, 7).Value = t.Category?.Name ?? "";
            ws.Cell(row, 8).Value = t.Description;
            ws.Cell(row, 9).Value = t.Notes;
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(filePath);
        return transactions.Count;
    }

    public async Task<int> ImportCsvAsync(string filePath, int defaultAccountId)
    {
        var lines = await File.ReadAllLinesAsync(filePath);
        if (lines.Length <= 1) return 0;

        var rows = new List<string[]>();
        foreach (var line in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            rows.Add(ParseCsvLine(line));
        }

        return await ImportRowsAsync(rows, defaultAccountId);
    }

    public async Task<int> ImportExcelAsync(string filePath, int defaultAccountId)
    {
        using var wb = new XLWorkbook(filePath);
        var ws = wb.Worksheet(1);
        var rows = new List<string[]>();

        foreach (var row in ws.RowsUsed().Skip(1))
        {
            rows.Add([
                row.Cell(1).GetFormattedString(),
                row.Cell(2).GetString(),
                row.Cell(3).GetString(),
                row.Cell(4).GetString(),
                row.Cell(5).GetString(),
                row.Cell(6).GetString(),
                row.Cell(7).GetString(),
                row.Cell(8).GetString(),
                row.Cell(9).GetString()
            ]);
        }

        return await ImportRowsAsync(rows, defaultAccountId);
    }

    private static async Task<List<Transaction>> LoadTransactionsForExportAsync()
    {
        await using var db = AppDbContext.Create();
        return await db.Transactions
            .Include(t => t.Account)
            .Include(t => t.ToAccount)
            .Include(t => t.Category)
            .OrderByDescending(t => t.Date)
            .ToListAsync();
    }

    private static async Task<int> ImportRowsAsync(List<string[]> rows, int defaultAccountId)
    {
        await using var db = AppDbContext.Create();
        var accounts = await db.Accounts.ToListAsync();
        var categories = await db.Categories.ToListAsync();
        var currencies = await db.Currencies.ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase);

        var defaultAccount = accounts.FirstOrDefault(a => a.Id == defaultAccountId) ?? accounts.FirstOrDefault();
        if (defaultAccount is null) return 0;

        var imported = 0;
        foreach (var cols in rows)
        {
            if (cols.Length < 3) continue;

            if (!DateTime.TryParse(cols[0], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                date = DateTime.Today;

            var type = string.IsNullOrWhiteSpace(cols[1]) ? "Expense" : cols[1].Trim();
            if (type is not ("Income" or "Expense" or "Transfer")) type = "Expense";

            if (!decimal.TryParse(cols[2], NumberStyles.Any, CultureInfo.InvariantCulture, out var amount) || amount <= 0)
                continue;

            var curCode = cols.Length > 3 && !string.IsNullOrWhiteSpace(cols[3])
                ? cols[3].Trim().ToUpperInvariant()
                : defaultAccount.CurrencyCode;
            if (!currencies.ContainsKey(curCode))
                curCode = defaultAccount.CurrencyCode;

            var account = cols.Length > 4 && !string.IsNullOrWhiteSpace(cols[4])
                ? accounts.FirstOrDefault(a => string.Equals(a.Name, cols[4].Trim(), StringComparison.OrdinalIgnoreCase)) ?? defaultAccount
                : defaultAccount;

            int? toAccountId = null;
            if (type == "Transfer" && cols.Length > 5 && !string.IsNullOrWhiteSpace(cols[5]))
            {
                toAccountId = accounts.FirstOrDefault(a => string.Equals(a.Name, cols[5].Trim(), StringComparison.OrdinalIgnoreCase))?.Id;
            }

            int? categoryId = null;
            if (type != "Transfer" && cols.Length > 6 && !string.IsNullOrWhiteSpace(cols[6]))
            {
                categoryId = categories.FirstOrDefault(c =>
                    string.Equals(c.Name, cols[6].Trim(), StringComparison.OrdinalIgnoreCase)
                    && string.Equals(c.Type, type, StringComparison.OrdinalIgnoreCase))?.Id;
            }

            var desc = cols.Length > 7 ? cols[7].Trim() : string.Empty;
            var notes = cols.Length > 8 ? cols[8].Trim() : string.Empty;

            db.Transactions.Add(new Transaction
            {
                Date = date,
                Type = type,
                Amount = amount,
                CurrencyCode = curCode,
                ExchangeRateSnapshot = currencies[curCode].RateToBase,
                AccountId = account.Id,
                ToAccountId = toAccountId,
                CategoryId = categoryId,
                Description = desc,
                Notes = notes
            });
            imported++;
        }

        await db.SaveChangesAsync();
        return imported;
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }

    private static string[] ParseCsvLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        result.Add(current.ToString());
        return result.ToArray();
    }
}
