using System;
using System.Text.Json.Serialization;

namespace TokenMonitor.Models;

public class UsageRecord
{
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }

    [JsonPropertyName("totalLimit")]
    public long TotalLimit { get; set; }

    [JsonPropertyName("used")]
    public long Used { get; set; }

    [JsonPropertyName("remaining")]
    public long Remaining { get; set; }

    [JsonPropertyName("usagePercent")]
    public double UsagePercent { get; set; }
}
