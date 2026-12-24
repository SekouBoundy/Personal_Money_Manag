using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using PersonalMoneyManager.Services;

namespace PersonalMoneyManager.Views;

public class CashflowChartControl : Control
{
    private List<MonthlyCashflowDto> _data = new();

    public void SetData(List<MonthlyCashflowDto> data)
    {
        _data = data;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 0 || h <= 0) return;

        var p = AppServices.Theme.Palette;
        var typeface = new Typeface("Inter, -apple-system, sans-serif");

        if (_data.Count == 0 || _data.All(c => c.IncomeInBase == 0 && c.ExpenseInBase == 0))
        {
            var emptyText = new FormattedText(
                "No cashflow data yet. Add transactions to view chart.",
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                12,
                new SolidColorBrush(p.TextSecondary));
            context.DrawText(emptyText, new Point((w - emptyText.Width) / 2, (h - emptyText.Height) / 2));
            return;
        }

        const double leftPad = 42;
        const double bottomPad = 26;
        const double topPad = 12;
        var chartW = w - leftPad;
        var chartH = h - topPad - bottomPad;
        if (chartH <= 10 || chartW <= 20) return;

        var maxVal = _data.Max(c => Math.Max(c.IncomeInBase, c.ExpenseInBase));
        if (maxVal <= 0) maxVal = 1;

        var incBrush = new SolidColorBrush(p.Income);
        var expBrush = new SolidColorBrush(p.Expense);
        var txtBrush = new SolidColorBrush(p.TextSecondary);
        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(45, p.TextSecondary.R, p.TextSecondary.G, p.TextSecondary.B)), 1);

        // Horizontal gridlines & Y-axis labels
        for (int line = 0; line <= 3; line++)
        {
            var y = topPad + chartH / 3.0 * line;
            context.DrawLine(gridPen, new Point(leftPad, y), new Point(w, y));

            var val = maxVal * (3 - line) / 3m;
            var labelStr = val >= 1000 ? $"${val / 1000m:0.#}k" : $"${val:0}";
            var yLbl = new FormattedText(labelStr, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 10, txtBrush);
            context.DrawText(yLbl, new Point(leftPad - yLbl.Width - 8, y - yLbl.Height / 2));
        }

        var groupW = chartW / _data.Count;
        var barW = Math.Clamp(groupW * 0.24, 12, 24);

        for (int i = 0; i < _data.Count; i++)
        {
            var item = _data[i];
            var cx = leftPad + groupW * i + groupW / 2.0;

            var incH = (double)(item.IncomeInBase / maxVal) * chartH;
            var expH = (double)(item.ExpenseInBase / maxVal) * chartH;

            if (incH > 0)
            {
                var bh = Math.Max(incH, 4);
                context.FillRectangle(incBrush, new Rect(cx - barW - 3, topPad + chartH - bh, barW, bh), 4);
            }
            if (expH > 0)
            {
                var bh = Math.Max(expH, 4);
                context.FillRectangle(expBrush, new Rect(cx + 3, topPad + chartH - bh, barW, bh), 4);
            }

            var lbl = new FormattedText(item.Label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 11, txtBrush);
            context.DrawText(lbl, new Point(cx - lbl.Width / 2.0, h - bottomPad + 6));
        }
    }
}

public class DonutChartControl : Control
{
    private List<CategorySliceDto> _slices = new();
    private string _centerTotal = "$0";

    public void SetData(List<CategorySliceDto> slices, string currencySymbol = "$")
    {
        _slices = slices;
        var total = slices.Sum(s => s.AmountInBase);
        _centerTotal = $"{currencySymbol}{total:N0}";
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var p = AppServices.Theme.Palette;
        var typeface = new Typeface("Inter, -apple-system, sans-serif");
        var boldTypeface = new Typeface("Inter, -apple-system, sans-serif", FontStyle.Normal, FontWeight.Bold);
        var center = new Point(88, 96);
        const double radius = 66;

        if (_slices.Count == 0 || _slices.Sum(s => s.AmountInBase) <= 0)
        {
            var ringPen = new Pen(new SolidColorBrush(Color.FromArgb(60, p.TextSecondary.R, p.TextSecondary.G, p.TextSecondary.B)), 20);
            context.DrawEllipse(null, ringPen, center, radius, radius);

            var emptyText = new FormattedText("No expenses", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 12, new SolidColorBrush(p.TextSecondary));
            context.DrawText(emptyText, new Point(center.X - emptyText.Width / 2, center.Y - emptyText.Height / 2));
            return;
        }

        var total = _slices.Sum(s => s.AmountInBase);
        double startDeg = -90.0;

        foreach (var s in _slices)
        {
            var sweepDeg = (double)(s.AmountInBase / total) * 360.0;
            if (sweepDeg < 0.5) continue;
            if (sweepDeg >= 359.9) sweepDeg = 359.9;

            var color = Color.TryParse(s.ColorHex, out var parsed) ? parsed : p.Accent;
            var pen = new Pen(new SolidColorBrush(color), 22);

            var startRad = startDeg * Math.PI / 180.0;
            var endRad = (startDeg + sweepDeg) * Math.PI / 180.0;
            var startPt = new Point(center.X + radius * Math.Cos(startRad), center.Y + radius * Math.Sin(startRad));
            var endPt = new Point(center.X + radius * Math.Cos(endRad), center.Y + radius * Math.Sin(endRad));

            var geom = new StreamGeometry();
            using (var ctx = geom.Open())
            {
                ctx.BeginFigure(startPt, false);
                ctx.ArcTo(endPt, new Size(radius, radius), 0, sweepDeg > 180.0, SweepDirection.Clockwise);
                ctx.EndFigure(false);
            }
            context.DrawGeometry(null, pen, geom);
            startDeg += sweepDeg;
        }

        // Center total inside donut
        var totalLbl = new FormattedText(_centerTotal, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, boldTypeface, 16, new SolidColorBrush(p.TextPrimary));
        var subLbl = new FormattedText("Total Spent", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 10, new SolidColorBrush(p.TextSecondary));
        context.DrawText(totalLbl, new Point(center.X - totalLbl.Width / 2, center.Y - totalLbl.Height + 2));
        context.DrawText(subLbl, new Point(center.X - subLbl.Width / 2, center.Y + 4));

        // Right-aligned legend
        double ly = 22;
        var txtBrush = new SolidColorBrush(p.TextPrimary);
        var pctBrush = new SolidColorBrush(p.TextSecondary);
        var rightEdge = Math.Max(Bounds.Width - 8, 320);

        foreach (var s in _slices.Take(5))
        {
            var color = Color.TryParse(s.ColorHex, out var parsed) ? parsed : p.Accent;
            context.DrawEllipse(new SolidColorBrush(color), null, new Point(182, ly + 8), 5, 5);
            var lbl = new FormattedText(s.Name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 12, txtBrush);
            var pct = new FormattedText($"{s.Percentage:0}%", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, boldTypeface, 12, txtBrush);
            context.DrawText(lbl, new Point(196, ly));
            context.DrawText(pct, new Point(rightEdge - pct.Width, ly));
            ly += 28;
        }
    }
}
