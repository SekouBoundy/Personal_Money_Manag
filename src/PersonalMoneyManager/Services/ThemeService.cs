using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Services;

public class ThemePalette
{
    public Color AppBg { get; init; }
    public Color SidebarBg { get; init; }
    public Color CardBg { get; init; }
    public Color Border { get; init; }
    public Color TextPrimary { get; init; }
    public Color TextSecondary { get; init; }
    public Color Accent { get; init; }
    public Color Income { get; init; }
    public Color IncomeSoft { get; init; }
    public Color Expense { get; init; }
    public Color ExpenseSoft { get; init; }
    public Color Warning { get; init; }
    public Color WarningSoft { get; init; }
    public Color InputBg { get; init; }
    public Color Danger { get; init; }
}

public class ThemeService
{
    private const string ThemeKey = "Theme";

    public string CurrentTheme { get; private set; } = "Light";

    public ThemePalette Palette => CurrentTheme == "Light" ? LightPalette : DarkPalette;

    public static readonly ThemePalette DarkPalette = new()
    {
        AppBg = Color.FromRgb(15, 23, 42),
        SidebarBg = Color.FromRgb(17, 24, 39),
        CardBg = Color.FromRgb(30, 41, 59),
        Border = Color.FromRgb(51, 65, 85),
        TextPrimary = Color.FromRgb(248, 250, 252),
        TextSecondary = Color.FromRgb(148, 163, 184),
        Accent = Color.FromRgb(99, 102, 241),
        Income = Color.FromRgb(16, 185, 129),
        IncomeSoft = Color.FromArgb(40, 16, 185, 129),
        Expense = Color.FromRgb(244, 63, 94),
        ExpenseSoft = Color.FromArgb(40, 244, 63, 94),
        Warning = Color.FromRgb(245, 158, 11),
        WarningSoft = Color.FromArgb(40, 245, 158, 11),
        InputBg = Color.FromRgb(15, 23, 42),
        Danger = Color.FromRgb(239, 68, 68)
    };

    public static readonly ThemePalette LightPalette = new()
    {
        AppBg = Color.FromRgb(244, 247, 251),
        SidebarBg = Colors.White,
        CardBg = Colors.White,
        Border = Color.FromRgb(226, 232, 240),
        TextPrimary = Color.FromRgb(15, 23, 42),
        TextSecondary = Color.FromRgb(100, 116, 139),
        Accent = Color.FromRgb(79, 70, 229),
        Income = Color.FromRgb(5, 150, 105),
        IncomeSoft = Color.FromRgb(236, 253, 245),
        Expense = Color.FromRgb(225, 29, 72),
        ExpenseSoft = Color.FromRgb(255, 241, 242),
        Warning = Color.FromRgb(217, 119, 6),
        WarningSoft = Color.FromRgb(254, 243, 199),
        InputBg = Color.FromRgb(248, 250, 252),
        Danger = Color.FromRgb(220, 38, 38)
    };

    public async Task<string> LoadAsync()
    {
        await using var db = AppDbContext.Create();
        var setting = await db.Settings.FindAsync(ThemeKey);
        CurrentTheme = string.Equals(setting?.Value, "Dark", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";
        ApplyTheme();
        return CurrentTheme;
    }

    public async Task<string> ToggleAsync()
    {
        var next = CurrentTheme == "Dark" ? "Light" : "Dark";
        await SetThemeAsync(next);
        return next;
    }

    public async Task SetThemeAsync(string themeName)
    {
        CurrentTheme = string.Equals(themeName, "Dark", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";
        await using var db = AppDbContext.Create();
        var setting = await db.Settings.FindAsync(ThemeKey);
        if (setting is null)
            db.Settings.Add(new Setting { Key = ThemeKey, Value = CurrentTheme });
        else
            setting.Value = CurrentTheme;
        await db.SaveChangesAsync();
        ApplyTheme();
    }

    public void ApplyTheme()
    {
        var app = Application.Current;
        if (app is null) return;

        app.RequestedThemeVariant = CurrentTheme == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;
        var p = Palette;

        SetBrush(app, "AppBgBrush", p.AppBg);
        SetBrush(app, "SidebarBgBrush", p.SidebarBg);
        SetBrush(app, "CardBgBrush", p.CardBg);
        SetBrush(app, "BorderBrush", p.Border);
        SetBrush(app, "TextPrimaryBrush", p.TextPrimary);
        SetBrush(app, "TextSecondaryBrush", p.TextSecondary);
        SetBrush(app, "AccentBrush", p.Accent);
        SetBrush(app, "IncomeBrush", p.Income);
        SetBrush(app, "IncomeSoftBrush", p.IncomeSoft);
        SetBrush(app, "ExpenseBrush", p.Expense);
        SetBrush(app, "ExpenseSoftBrush", p.ExpenseSoft);
        SetBrush(app, "WarningBrush", p.Warning);
        SetBrush(app, "WarningSoftBrush", p.WarningSoft);
        SetBrush(app, "InputBgBrush", p.InputBg);
        SetBrush(app, "DangerBrush", p.Danger);
    }

    private static void SetBrush(Application app, string key, Color color)
    {
        if (app.Resources.TryGetValue(key, out var existing) && existing is SolidColorBrush brush)
            brush.Color = color;
        else
            app.Resources[key] = new SolidColorBrush(color);
    }
}
