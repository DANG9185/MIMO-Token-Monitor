using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading;
using Microsoft.Extensions.Logging;
using TokenMonitor.Logging;
using TokenMonitor.Models;
using TokenMonitor.Services;
using TokenMonitor.Views;

namespace TokenMonitor;

public partial class MainWindow : Window
{
    private static readonly SolidColorBrush TopMostActiveBrush = new(Color.FromRgb(0x89, 0xB4, 0xFA));
    private static readonly SolidColorBrush TopMostInactiveBrush = new(Color.FromRgb(0xA6, 0xAD, 0xC8));

    private readonly UsageTracker _usageTracker;
    private readonly PersistenceService _persistenceService;
    private readonly WebScraperProvider _scraperProvider;
    private readonly WebViewUsageProvider _webViewProvider;
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _timer;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<WebScraperProvider> _logger;
    private bool _isUpdating;
    private readonly CancellationTokenSource _shutdownTokenSource = new();

    public MainWindow()
    {
        InitializeComponent();
        
        // Setup file logging
        var runtimePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mimo_runtime");
        var logPath = Path.Combine(runtimePath, "logs");
        
        _loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddProvider(new FileLoggerProvider(logPath));
        });

        _logger = _loggerFactory.CreateLogger<WebScraperProvider>();
        _persistenceService = new PersistenceService(
            _loggerFactory.CreateLogger<PersistenceService>());
        _settings = _persistenceService.LoadSettings();
        _usageTracker = new UsageTracker(_persistenceService);
        _scraperProvider = new WebScraperProvider(_settings, _logger);
        _webViewProvider = new WebViewUsageProvider(
            _loggerFactory.CreateLogger<WebViewUsageProvider>());
        DataContext = _usageTracker;
        
        // Load price settings
        if (_settings.General.TotalPrice > 0)
        {
            _usageTracker.UpdateTotalPrice(_settings.General.TotalPrice, _settings.General.CurrencySymbol);
        }
        
        // Restore window position
        Left = _settings.General.WindowLeft;
        Top = _settings.General.WindowTop;
        
        // Setup timer
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(_settings.General.RefreshIntervalSeconds)
        };
        _timer.Tick += Timer_Tick;
        
        _logger.LogInformation("Application started");
    }

    private async void Timer_Tick(object? sender, EventArgs e)
    {
        await PollUsageAsync();
    }

    private async Task PollUsageAsync()
    {
        if (_isUpdating) return;

        _isUpdating = true;
        _usageTracker.SetDataSourceStatus("刷新中", "正在获取最新用量", "#F9E2AF");
        try
        {
            _logger.LogInformation("Polling started...");
            var record = await _webViewProvider.GetUsageAsync(_shutdownTokenSource.Token);
            var usedCookieFallback = false;
            if (record == null && !string.IsNullOrWhiteSpace(_settings.Scraper.Cookie))
            {
                usedCookieFallback = true;
                _logger.LogInformation("Using manual Cookie fallback");
                record = await _scraperProvider.GetUsageAsync(_shutdownTokenSource.Token);
            }

            if (record != null)
            {
                _logger.LogInformation("Got data: {Used}/{Total}", record.Used, record.TotalLimit);
                _usageTracker.UpdateUsage(record);
                _usageTracker.ClearCookieWarning();
                if (usedCookieFallback)
                {
                    _usageTracker.SetDataSourceStatus(
                        "Cookie", $"Cookie 兜底 · {_usageTracker.FormattedLastUpdated} 更新", "#FAB387");
                    _logger.LogInformation("Usage updated through manual Cookie fallback");
                }
                else
                {
                    _usageTracker.SetDataSourceStatus(
                        "WebView2", $"WebView2 · {_usageTracker.FormattedLastUpdated} 更新", "#A6E3A1");
                }
            }
            else
            {
                _usageTracker.SetDataSourceStatus("需登录", "无法获取用量，请登录或检查 Cookie", "#F38BA8");
                _logger.LogWarning("No data returned from scraper");

                // Cookie 连续失败 2 次时提醒用户
                if (_scraperProvider.ConsecutiveCookieFailures >= 2)
                {
                    _usageTracker.ShowCookieWarning(_scraperProvider.LastStatusCode);
                    _logger.LogWarning("Cookie may have expired, consecutive failures: {Count}",
                        _scraperProvider.ConsecutiveCookieFailures);
                }
                else if (_webViewProvider.IsAuthenticationRequired &&
                         string.IsNullOrWhiteSpace(_settings.Scraper.Cookie))
                {
                    _usageTracker.ShowAuthenticationWarning("WebView2 未登录，请在设置中登录 MiMo");
                }
            }
        }
        catch (OperationCanceledException) when (_shutdownTokenSource.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during polling: {Message}", ex.Message);
        }
        finally
        {
            _isUpdating = false;
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        DragMove();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var settingsPanel = new SettingsPanel(
            _settings, _persistenceService, OnSettingsSaved, OpenWebViewLogin);
        var settingsWindow = new Window
        {
            Title = "MIMO Token Monitor 设置",
            Width = 440,
            Height = 650,
            MinWidth = 400,
            MinHeight = 520,
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = settingsPanel,
            Background = new SolidColorBrush(Color.FromRgb(0x18, 0x18, 0x25))
        };
        settingsWindow.ShowDialog();
    }

    private async void OpenWebViewLogin()
    {
        var environment = _webViewProvider.Environment;
        if (environment == null)
        {
            MessageBox.Show("WebView2 尚未初始化，请稍后重试。", "提示",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var activeWindow = Application.Current.Windows
            .OfType<Window>()
            .FirstOrDefault(window => window.IsActive) ?? this;
        var loginWindow = new WebViewLoginWindow(environment) { Owner = activeWindow };
        if (loginWindow.ShowDialog() == true)
        {
            await _webViewProvider.RefreshAfterLoginAsync();
            _usageTracker.ClearCookieWarning();
            await PollUsageAsync();
        }
    }

    private void OnSettingsSaved()
    {
        _scraperProvider.RefreshCookie();
        _usageTracker.UpdateTotalPrice(_settings.General.TotalPrice, _settings.General.CurrencySymbol);
        _timer.Interval = TimeSpan.FromSeconds(_settings.General.RefreshIntervalSeconds);
        _timer.Start();
    }

    private void Details_Click(object sender, RoutedEventArgs e)
    {
        var isOpening = DetailsPanel.Visibility != Visibility.Visible;
        DetailsPanel.Visibility = isOpening ? Visibility.Visible : Visibility.Collapsed;
        DetailsButton.Content = isOpening ? "⌃" : "⌄";
        DetailsButton.ToolTip = isOpening ? "收起详情" : "展开详情";
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void TopMost_Click(object sender, RoutedEventArgs e)
    {
        Topmost = !Topmost;
        TopMostButton.Foreground = Topmost ? TopMostActiveBrush : TopMostInactiveBrush;
        TopMostButton.ToolTip = Topmost ? "取消置顶" : "始终置于顶部";
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OpenSettingsFile_Click(object sender, RoutedEventArgs e)
    {
        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mimo_runtime", "settings.json");
        if (!File.Exists(path))
        {
            _persistenceService.SaveSettings(_settings);
        }
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
    }

    private void OpenLogFile_Click(object sender, RoutedEventArgs e)
    {
        var fileName = $"app-{DateTime.Now:yyyy-MM-dd}.log";
        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mimo_runtime", "logs", fileName);
        if (!File.Exists(path))
        {
            File.WriteAllText(path, "");
        }
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await PollUsageAsync();
        _timer.Start();
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        _timer.Stop();
        _shutdownTokenSource.Cancel();

        _settings.General.WindowLeft = Left;
        _settings.General.WindowTop = Top;

        try
        {
            _persistenceService.SaveSettings(_settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings on exit");
        }

        _persistenceService.Flush();
        _scraperProvider.Dispose();
        _webViewProvider.Dispose();
        _shutdownTokenSource.Dispose();
        _loggerFactory.Dispose();
    }
}
