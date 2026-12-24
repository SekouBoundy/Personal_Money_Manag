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

        const double bottomPad = 24;
        const double topPad = 10;
        var chartH = h - topPad - bottomPad;
        if (chartH <= 10) return;

        var maxVal = _data.Max(c => Math.Max(c.IncomeInBase, c.ExpenseInBase));
        if (maxVal <= 0) maxVal = 1;

        var groupW = w / _data.Count;
        var barW = Math.Clamp(groupW * 0.28, 10, 28);

        var incBrush = new SolidColorBrush(p.Income);
        var expBrush = new SolidColorBrush(p.Expense);
        var txtBrush = new SolidColorBrush(p.TextSecondary);
        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(45, p.TextSecondary.R, p.TextSecondary.G, p.TextSecondary.B)), 1);

        for (int line = 0; line <= 3; line++)
        {
            var y = topPad + chartH / 3.0 * line;
            context.DrawLine(gridPen, new Point(0, y), new Point(w, y));
        }

        for (int i = 0; i < _data.Count; i++)
        {
            var item = _data[i];
            var cx = groupW * i + groupW / 2.0;

            var incH = (double)(item.IncomeInBase / maxVal) * chartH;
            var expH = (double)(item.ExpenseInBase / maxVal) * chartH;

            if (incH > 0)
            {
                var bh = Math.Max(incH, 3);
                context.FillRectangle(incBrush, new Rect(cx - barW - 2, topPad + chartH - bh, barW, bh), 3);
            }
            if (expH > 0)
            {
                var bh = Math.Max(expH, 3);
                context.FillRectangle(expBrush, new Rect(cx + 2, topPad + chartH - bh, barW, bh), 3);
            }

            var lbl = new FormattedText(item.Label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 11, txtBrush);
            context.DrawText(lbl, new Point(cx - lbl.Width / 2.0, h - bottomPad + 4));
        }
    }
}

public class DonutChartControl : Control
{
    private List<CategorySliceDto> _slices = new();

    public void SetData(List<CategorySliceDto> slices)
    {
        _slices = slices;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var p = AppServices.Theme.Palette;
        var typeface = new Typeface("Inter, -apple-system, sans-serif");
        var center = new Point(92, 96);
        const double radius = 72;

        if (_slices.Count == 0 || _slices.Sum(s => s.AmountInBase) <= 0)
        {
            var ringPen = new Pen(new SolidColorBrush(Color.FromArgb(60, p.TextSecondary.R, p.TextSecondary.G, p.TextSecondary.B)), 22);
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
            var pen = new Pen(new SolidColorBrush(color), 24);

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

        double ly = 16;
        var txtBrush = new SolidColorBrush(p.TextPrimary);
        foreach (var s in _slices.Take(7))
        {
            var color = Color.TryParse(s.ColorHex, out var parsed) ? parsed : p.Accent;
            context.DrawEllipse(new SolidColorBrush(color), null, new Point(195, ly + 8), 5, 5);
            var lbl = new FormattedText($"{s.Name} ({s.Percentage:0}%)", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 12, txtBrush);
            context.DrawText(lbl, new Point(208, ly));
            ly += 24;
        }
    }
}
