using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using TokenMonitor.Models;

namespace TokenMonitor.Services;

public class WebScraperProvider : IUsageProvider, IDisposable
{
    private readonly AppSettings _settings;
    private readonly ILogger<WebScraperProvider> _logger;
    private HttpClient? _httpClient;
    private const string UsageApiUrl = "https://platform.xiaomimimo.com/api/v1/tokenPlan/usage";

    // Cookie 失败追踪
    private int _consecutiveCookieFailures;
    public int ConsecutiveCookieFailures => _consecutiveCookieFailures;
    public bool IsCookieError { get; private set; }
    public HttpStatusCode? LastStatusCode { get; private set; }

    public WebScraperProvider(AppSettings settings, ILogger<WebScraperProvider> logger)
    {
        _settings = settings;
        _logger = logger;
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(30);

        _httpClient.DefaultRequestHeaders.Add("accept", "*/*");
        _httpClient.DefaultRequestHeaders.Add("accept-language", "en");
        _httpClient.DefaultRequestHeaders.Add("x-timezone", "Asia/Shanghai");
        _httpClient.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/148.0.0.0 Safari/537.36");
        _httpClient.DefaultRequestHeaders.Add("referer", "https://platform.xiaomimimo.com/console/plan-manage");
    }

    public async Task<UsageRecord?> GetUsageAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (_httpClient == null) return null;

            _logger.LogInformation("Calling API: {Url}", UsageApiUrl);

            // Create request with cookie per-request (not in DefaultRequestHeaders)
            using var request = new HttpRequestMessage(HttpMethod.Get, UsageApiUrl);

            if (!string.IsNullOrEmpty(_settings.Scraper.Cookie))
            {
                request.Headers.Add("Cookie", _settings.Scraper.Cookie);
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken);

            // 检查 Cookie 相关错误 (401/403)
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                _consecutiveCookieFailures++;
                IsCookieError = true;
                LastStatusCode = response.StatusCode;
                _logger.LogWarning("Cookie error detected: {StatusCode}, consecutive failures: {Count}",
                    response.StatusCode, _consecutiveCookieFailures);
                return null;
            }

            response.EnsureSuccessStatusCode();

            // 成功时重置计数
            _consecutiveCookieFailures = 0;
            IsCookieError = false;
            LastStatusCode = null;

            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            _logger.LogInformation("API response received, length: {Length}", json.Length);

            // Parse the JSON response
            var result = ParseApiResponse(json, _logger);
            if (result == null)
            {
                _logger.LogWarning("Failed to parse API response");
            }
            return result;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP request failed: {Message}", ex.Message);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to call API: {Message}", ex.Message);
            return null;
        }
    }

    public void RefreshCookie()
    {
        // Cookie is read from _settings.Scraper.Cookie per-request,
        // no need to recreate HttpClient.
    }

    internal static UsageRecord? ParseApiResponse(string json, ILogger logger)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            
            // Check code is 0 (success)
            if (!root.TryGetProperty("code", out var code) || code.GetInt32() != 0)
                return null;
            
            if (!root.TryGetProperty("data", out var data))
                return null;
            
            // Get usage.items[0] - the plan_total_token
            if (data.TryGetProperty("usage", out var usage))
            {
                if (usage.TryGetProperty("items", out var items) && items.GetArrayLength() > 0)
                {
                    var firstItem = items[0];
                    
                    long used = 0;
                    long limit = 0;
                    
                    if (firstItem.TryGetProperty("used", out var usedElement))
                        used = usedElement.GetInt64();
                    
                    if (firstItem.TryGetProperty("limit", out var limitElement))
                        limit = limitElement.GetInt64();
                    
                    if (limit > 0)
                    {
                        var remaining = Math.Max(0, limit - used);
                        var usagePercent = (double)used / limit * 100;
                        
                        return new UsageRecord
                        {
                            TotalLimit = limit,
                            Used = used,
                            Remaining = remaining,
                            UsagePercent = Math.Round(usagePercent, 2),
                            Timestamp = DateTime.Now
                        };
                    }
                }
            }
            
            return null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to parse API response");
            return null;
        }
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
        _httpClient = null;
    }
}
