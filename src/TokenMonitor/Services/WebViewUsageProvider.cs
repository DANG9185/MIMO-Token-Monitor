using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.Windows;
using TokenMonitor.Models;

namespace TokenMonitor.Services;

public sealed class WebViewUsageProvider : IUsageProvider, IDisposable
{
    private const string UsageApiUrl = "https://platform.xiaomimimo.com/api/v1/tokenPlan/usage";

    private readonly ILogger<WebViewUsageProvider> _logger;
    private readonly HttpClient _httpClient;
    private WebView2? _webView;
    private Window? _hostWindow;
    private Task? _initializationTask;

    public WebViewUsageProvider(ILogger<WebViewUsageProvider> logger)
    {
        _logger = logger;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("accept", "*/*");
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("accept-language", "zh-CN,zh;q=0.9");
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("x-timezone", "Asia/Shanghai");
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/148.0.0.0 Safari/537.36");
        _httpClient.DefaultRequestHeaders.Referrer = new Uri("https://platform.xiaomimimo.com/console/plan-manage");
    }

    public CoreWebView2Environment? Environment => _webView?.CoreWebView2?.Environment;
    public bool IsAuthenticationRequired { get; private set; }

    public async Task InitializeAsync()
    {
        _initializationTask ??= InitializeCoreAsync();
        try
        {
            await _initializationTask;
        }
        catch
        {
            _initializationTask = null;
            throw;
        }
    }

    private async Task InitializeCoreAsync()
    {
        var userDataFolder = Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
            "TokenMonitor", "WebView2");
        Directory.CreateDirectory(userDataFolder);

        _webView = new WebView2();
        _hostWindow = new Window
        {
            Width = 2,
            Height = 2,
            Left = -32000,
            Top = -32000,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Content = _webView
        };
        _hostWindow.Show();

        var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: userDataFolder);
        await _webView.EnsureCoreWebView2Async(environment);

        _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
        _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
        _logger.LogInformation("WebView2 authentication environment initialized");
    }

    public async Task<UsageRecord?> GetUsageAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await InitializeAsync();
            cancellationToken.ThrowIfCancellationRequested();

            var result = await RequestWithWebViewCookiesAsync(cancellationToken);

            if (result?.Status is 401 or 403)
            {
                IsAuthenticationRequired = true;
                _logger.LogWarning("WebView2 login is required, status: {Status}", result.Status);
                return null;
            }

            if (result?.Status != 200 || string.IsNullOrEmpty(result.Body))
            {
                _logger.LogWarning("WebView2 usage request failed, status: {Status}", result?.Status ?? 0);
                return null;
            }

            var record = WebScraperProvider.ParseApiResponse(result.Body, _logger);
            IsAuthenticationRequired = record == null;
            return record;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "WebView2 usage request failed; manual Cookie fallback will be used");
            return null;
        }
    }

    public Task RefreshAfterLoginAsync()
    {
        IsAuthenticationRequired = false;
        return Task.CompletedTask;
    }

    private async Task<WebViewFetchResult?> RequestWithWebViewCookiesAsync(
        CancellationToken cancellationToken)
    {
        if (_webView?.CoreWebView2 == null)
        {
            return null;
        }

        var cookies = await _webView.CoreWebView2.CookieManager
            .GetCookiesAsync(UsageApiUrl)
            .WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        if (cookies.Count == 0)
        {
            IsAuthenticationRequired = true;
            _logger.LogWarning("No MiMo cookies are available in the WebView2 profile");
            return null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, UsageApiUrl);
        var cookieHeader = string.Join("; ", cookies.Select(cookie => $"{cookie.Name}={cookie.Value}"));
        request.Headers.TryAddWithoutValidation("Cookie", cookieHeader);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogInformation("WebView2-authenticated usage response received, status: {Status}",
            (int)response.StatusCode);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            IsAuthenticationRequired = true;
        }

        return new WebViewFetchResult { Status = (int)response.StatusCode, Body = body };
    }

    public void Dispose()
    {
        _webView?.Dispose();
        _webView = null;
        _hostWindow?.Close();
        _hostWindow = null;
        _httpClient.Dispose();
    }

    private sealed class WebViewFetchResult
    {
        [System.Text.Json.Serialization.JsonPropertyName("status")]
        public int Status { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("body")]
        public string Body { get; set; } = string.Empty;
    }
}
