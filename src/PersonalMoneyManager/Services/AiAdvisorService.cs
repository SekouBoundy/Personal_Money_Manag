using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Services;

public class AiAdvisorService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(25) };

    public async Task<List<AiChatMessage>> GetHistoryAsync()
    {
        await using var db = AppDbContext.Create();
        return await db.AiChatMessages.OrderBy(m => m.Id).ToListAsync();
    }

    public async Task<AiChatMessage> AskAsync(string question)
    {
        var trimmed = question.Trim();
        await using var db = AppDbContext.Create();
        db.AiChatMessages.Add(new AiChatMessage { Role = "user", Content = trimmed });
        await db.SaveChangesAsync();

        var summary = await AppServices.Finance.GetDashboardSummaryAsync(DateTime.Today.Year, DateTime.Today.Month);
        var slices = await AppServices.Finance.GetCategoryBreakdownAsync(DateTime.Today.Year, DateTime.Today.Month);
        var overdueInvoices = await db.Invoices
            .Where(i => i.Direction == "Receivable" && i.Status == "Overdue")
            .ToListAsync();
        var pendingPayables = await db.Invoices
            .Where(i => i.Direction == "Payable" && i.Status != "Paid")
            .ToListAsync();

        var apiKeySetting = await db.Settings.FindAsync("OpenAiApiKey");
        var apiKey = !string.IsNullOrWhiteSpace(apiKeySetting?.Value)
            ? apiKeySetting.Value
            : Environment.GetEnvironmentVariable("OPENAI_API_KEY");

        string replyText;
        string? actionTarget = null;
        string? actionLabel = null;

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            replyText = await CallOpenAiAsync(apiKey, trimmed, summary, slices, overdueInvoices, pendingPayables);
        }
        else
        {
            (replyText, actionTarget, actionLabel) = BuildGroundedLocalAnalysis(
                trimmed, summary, slices, overdueInvoices, pendingPayables);
        }

        var assistantMsg = new AiChatMessage
        {
            Role = "assistant",
            Content = replyText,
            ActionTarget = actionTarget,
            ActionLabel = actionLabel
        };
        db.AiChatMessages.Add(assistantMsg);
        await db.SaveChangesAsync();
        return assistantMsg;
    }

    private static (string Text, string? Target, string? Label) BuildGroundedLocalAnalysis(
        string q,
        DashboardSummaryDto summary,
        List<CategorySliceDto> slices,
        List<Invoice> overdueInvoices,
        List<Invoice> pendingPayables)
    {
        var lower = q.ToLowerInvariant();
        var sym = summary.BaseCurrencySymbol;
        var overdueTotal = overdueInvoices.Sum(i => i.Amount);
        var payableTotal = pendingPayables.Sum(i => i.Amount);
        var margin = summary.MonthlyIncome > 0
            ? (summary.MonthlyNet / summary.MonthlyIncome) * 100m
            : 0m;

        if (lower.Contains("runway") || lower.Contains("cash"))
        {
            var monthlyBurn = summary.MonthlyExpense > 0 ? summary.MonthlyExpense : 1m;
            var runwayMonths = summary.TotalBalance / monthlyBurn;
            return (
                $"Live DB Cash Runway Analysis:\n" +
                $"• Current Cash Position: {sym}{summary.TotalBalance:N2}\n" +
                $"• Monthly Operating Expenses: {sym}{summary.MonthlyExpense:N2}\n" +
                $"• Estimated Cash Runway: {runwayMonths:0.0} months (even with $0 new revenue)\n" +
                $"• Incoming Overdue Receivables: +{sym}{overdueTotal:N2} across {overdueInvoices.Count} invoice(s).",
                overdueInvoices.Count > 0 ? "Invoices" : null,
                overdueInvoices.Count > 0 ? "Open Overdue Invoices →" : null);
        }

        if (lower.Contains("expense") || lower.Contains("cut") || lower.Contains("cost"))
        {
            var topLines = slices.Take(3)
                .Select(s => $"• {s.Name}: {sym}{s.AmountInBase:N2} ({s.Percentage:0.0}% of OPEX)")
                .ToList();
            var breakdown = topLines.Count > 0 ? string.Join("\n", topLines) : "• No expenses recorded this month.";
            return (
                $"Top Operating Expenses (from your live ledger):\n{breakdown}\n\n" +
                $"Total OPEX this month is {sym}{summary.MonthlyExpense:N2}. Trimming the top category by 10% saves ~{sym}{(slices.FirstOrDefault()?.AmountInBase ?? 0m) * 0.10m:N2}/month.",
                "Budgets",
                "Review Project Budgets →");
        }

        if (lower.Contains("invoice") || lower.Contains("overdue") || lower.Contains("receivable") || lower.Contains("payable"))
        {
            var invLines = overdueInvoices.Select(i => $"• {i.InvoiceNumber} ({i.PartyName}): {sym}{i.Amount:N2}").ToList();
            var listStr = invLines.Count > 0 ? string.Join("\n", invLines) : "• No overdue invoices.";
            return (
                $"Receivables & Payables Summary:\n{listStr}\n\n" +
                $"• Total Overdue A/R: {sym}{overdueTotal:N2}\n" +
                $"• Upcoming Vendor Bills (A/P): {sym}{payableTotal:N2}",
                "Invoices",
                "Open Invoices & Payables →");
        }

        return (
            $"Based on your live {AppServices.Workspace.Company.Name} database:\n" +
            $"• Monthly Revenue: {sym}{summary.MonthlyIncome:N2} | OPEX: {sym}{summary.MonthlyExpense:N2}\n" +
            $"• Net Profit: {sym}{summary.MonthlyNet:N2} ({margin:0.1}% margin)\n" +
            $"• {overdueInvoices.Count} overdue client invoice(s) totaling {sym}{overdueTotal:N2}.\n\n" +
            $"Collecting those overdue invoices would boost your cash position to {sym}{(summary.TotalBalance + overdueTotal):N2}.",
            overdueInvoices.Count > 0 ? "Invoices" : null,
            overdueInvoices.Count > 0 ? "Open Overdue Invoices →" : null);
    }

    private static async Task<string> CallOpenAiAsync(
        string apiKey,
        string question,
        DashboardSummaryDto summary,
        List<CategorySliceDto> slices,
        List<Invoice> overdue,
        List<Invoice> payables)
    {
        try
        {
            var contextJson = JsonSerializer.Serialize(new
            {
                Company = AppServices.Workspace.Company.Name,
                BusinessType = AppServices.Workspace.Company.BusinessType,
                CashPosition = summary.TotalBalance,
                MonthlyRevenue = summary.MonthlyIncome,
                MonthlyOpex = summary.MonthlyExpense,
                NetProfit = summary.MonthlyNet,
                TopExpenseCategories = slices.Take(5),
                OverdueInvoicesCount = overdue.Count,
                OverdueInvoicesTotal = overdue.Sum(i => i.Amount),
                PendingPayablesTotal = payables.Sum(i => i.Amount)
            });

            var payload = JsonSerializer.Serialize(new
            {
                model = "gpt-4o-mini",
                messages = new object[]
                {
                    new { role = "system", content = $"You are a concise AI Financial Advisor inside BizFlow Money Manager. Answer using ONLY this live database summary: {contextJson}" },
                    new { role = "user", content = question }
                },
                max_tokens = 250
            });

            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");

            using var resp = await Http.SendAsync(req);
            if (!resp.IsSuccessStatusCode)
                return $"AI API returned {(int)resp.StatusCode}. Falling back to local DB summary:\n" +
                       BuildGroundedLocalAnalysis(question, summary, slices, overdue, payables).Text;

            var body = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "No response.";
        }
        catch
        {
            return BuildGroundedLocalAnalysis(question, summary, slices, overdue, payables).Text;
        }
    }
}
