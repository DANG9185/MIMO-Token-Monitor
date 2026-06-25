using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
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
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _timer;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<WebScraperProvider> _logger;
    private MonitorPanel? _monitorPanel;
    private bool _isUpdating;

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
        
        // Navigate to monitor panel
        _monitorPanel = new MonitorPanel(_usageTracker);
        ContentFrame.Navigate(_monitorPanel);
        
        _logger.LogInformation("Application started");
    }

    private async void Timer_Tick(object? sender, EventArgs e)
    {
        if (_isUpdating) return;

        _isUpdating = true;
        try
        {
            _logger.LogInformation("Polling started...");
            var record = await _scraperProvider.GetUsageAsync();
            if (record != null)
            {
                _logger.LogInformation("Got data: {Used}/{Total}", record.Used, record.TotalLimit);
                _usageTracker.UpdateUsage(record);
                _usageTracker.ClearCookieWarning();
            }
            else
            {
                _logger.LogWarning("No data returned from scraper");

                // Cookie 连续失败 2 次时提醒用户
                if (_scraperProvider.ConsecutiveCookieFailures >= 2)
                {
                    _usageTracker.ShowCookieWarning(_scraperProvider.LastStatusCode);
                    _logger.LogWarning("Cookie may have expired, consecutive failures: {Count}",
                        _scraperProvider.ConsecutiveCookieFailures);
                }
            }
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
        _timer.Stop();
        var settingsPanel = new SettingsPanel(_settings, _persistenceService, OnSettingsSaved);
        ContentFrame.Navigate(settingsPanel);
    }

    private void OnSettingsSaved()
    {
        _scraperProvider.RefreshCookie();
        _usageTracker.UpdateTotalPrice(_settings.General.TotalPrice, _settings.General.CurrencySymbol);
        _timer.Start();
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

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _timer.Start();
    }

    private void ContentFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
    {
        // Restart timer when navigating back to monitor panel
        if (e.Content is MonitorPanel)
        {
            if (!_timer.IsEnabled)
            {
                _timer.Start();
            }
        }
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        _timer.Stop();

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
        _loggerFactory.Dispose();
    }
}
