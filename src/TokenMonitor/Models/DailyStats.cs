using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace TokenMonitor.Models;

public class DailyStats
{
    [JsonPropertyName("date")]
    public string Date { get; set; } = "";

    [JsonPropertyName("records")]
    public List<UsageRecord> Records { get; set; } = new();

    [JsonPropertyName("summary")]
    public DailySummary Summary { get; set; } = new();
}

public class DailySummary
{
    [JsonPropertyName("startUsed")]
    public long StartUsed { get; set; }

    [JsonPropertyName("endUsed")]
    public long EndUsed { get; set; }

    [JsonPropertyName("dailyUsage")]
    public long DailyUsage { get; set; }

    [JsonPropertyName("requestCount")]
    public int RequestCount { get; set; }
}
