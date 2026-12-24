namespace PersonalMoneyManager.Models;

public class Currency
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;

    /// <summary>
    /// How many units of the base currency (USD) equal 1 unit of this currency.
    /// USD = 1.0, TRY example = 0.029 (editable manually by the user).
    /// </summary>
    public decimal RateToBase { get; set; } = 1.0m;

    public bool IsBase { get; set; }

    public string DisplayLabel => $"{Code} ({Symbol})";
}
