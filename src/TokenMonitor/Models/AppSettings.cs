using System.Text.Json.Serialization;

namespace TokenMonitor.Models;

public class AppSettings
{
    [JsonPropertyName("scraper")]
    public ScraperSettings Scraper { get; set; } = new();

    [JsonPropertyName("general")]
    public GeneralSettings General { get; set; } = new();
}

public class ScraperSettings
{
    [JsonPropertyName("loginUrl")]
    public string LoginUrl { get; set; } = "https://platform.xiaomimimo.com/login";

    [JsonPropertyName("usageUrl")]
    public string UsageUrl { get; set; } = "https://platform.xiaomimimo.com/usage";

    [JsonPropertyName("cookie")]
    public string Cookie { get; set; } = "";

    [JsonPropertyName("selectors")]
    public SelectorSettings Selectors { get; set; } = new();
}

public class SelectorSettings
{
    [JsonPropertyName("usageFigure")]
    public string UsageFigure { get; set; } = ".Part1_usageFigure__bc0f900c";

    [JsonPropertyName("totalLimit")]
    public string TotalLimit { get; set; } = "#total-limit";

    [JsonPropertyName("used")]
    public string Used { get; set; } = "#used-amount";

    [JsonPropertyName("remaining")]
    public string Remaining { get; set; } = "#remaining-amount";
}

public class GeneralSettings
{
    [JsonPropertyName("refreshIntervalSeconds")]
    public int RefreshIntervalSeconds { get; set; } = 30;

    [JsonPropertyName("windowLeft")]
    public double WindowLeft { get; set; } = 100;

    [JsonPropertyName("windowTop")]
    public double WindowTop { get; set; } = 100;

    [JsonPropertyName("totalPrice")]
    public double TotalPrice { get; set; } = 0;

    [JsonPropertyName("currencySymbol")]
    public string CurrencySymbol { get; set; } = "¥";
}
