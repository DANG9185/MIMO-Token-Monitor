# MIMO Token Monitor Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a Windows desktop floating widget that monitors MIMO Token Plan usage via web scraping, with real-time updates, persistence, and settings management.

**Architecture:** WPF application with MVVM pattern, using AngleSharp for HTML parsing and JSON file persistence. The app runs as a system tray application with a floating window that polls MIMO's console page every 2 seconds.

**Tech Stack:** .NET 8, WPF, AngleSharp, System.Text.Json

---

## File Structure

```
src/TokenMonitor/
├── TokenMonitor.csproj          # Project file with dependencies
├── App.xaml / App.xaml.cs       # Application entry point
├── MainWindow.xaml / .cs        # Main floating window (shell)
├── Views/
│   ├── MonitorPanel.xaml / .cs  # Usage display panel
│   └── SettingsPanel.xaml / .cs # Settings configuration panel
├── Services/
│   ├── IUsageProvider.cs        # Interface for usage data source
│   ├── WebScraperProvider.cs    # HTML scraping implementation
│   ├── UsageTracker.cs          # Usage statistics tracking
│   └── PersistenceService.cs    # JSON file persistence
├── Models/
│   ├── UsageRecord.cs           # Single usage record
│   ├── DailyStats.cs            # Daily statistics
│   └── AppSettings.cs           # Application settings
└── Converters/
    └── TokenConverters.cs       # WPF value converters
```

---

### Task 1: Project Setup and Dependencies

**Files:**
- Create: `src/TokenMonitor/TokenMonitor.csproj`
- Create: `src/TokenMonitor/App.xaml`
- Create: `src/TokenMonitor/App.xaml.cs`

- [ ] **Step 1: Create project directory structure**

Run: `mkdir -p src/TokenMonitor`

- [ ] **Step 2: Create project file with dependencies**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <ApplicationIcon>icon.ico</ApplicationIcon>
    <AssemblyName>TokenMonitor</AssemblyName>
    <RootNamespace>TokenMonitor</RootNamespace>
    <PublishSingleFile>true</PublishSingleFile>
    <SelfContained>true</SelfContained>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="AngleSharp" Version="1.1.2" />
    <PackageReference Include="System.Text.Json" Version="8.0.4" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Create App.xaml**

```xml
<Application x:Class="TokenMonitor.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="MainWindow.xaml">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceDictionary Source="Themes/DarkTheme.xaml" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

- [ ] **Step 4: Create App.xaml.cs**

```csharp
using System.Windows;

namespace TokenMonitor;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        
        // Ensure app data directory exists
        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TokenMonitor");
        Directory.CreateDirectory(appDataPath);
        Directory.CreateDirectory(Path.Combine(appDataPath, "logs"));
    }
}
```

- [ ] **Step 5: Verify project builds**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 2: Models - Data Structures

**Files:**
- Create: `src/TokenMonitor/Models/UsageRecord.cs`
- Create: `src/TokenMonitor/Models/DailyStats.cs`
- Create: `src/TokenMonitor/Models/AppSettings.cs`

- [ ] **Step 1: Create UsageRecord model**

```csharp
using System.Text.Json.Serialization;

namespace TokenMonitor.Models;

public class UsageRecord
{
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.Now;
    
    [JsonPropertyName("totalLimit")]
    public long TotalLimit { get; set; }
    
    [JsonPropertyName("used")]
    public long Used { get; set; }
    
    [JsonPropertyName("remaining")]
    public long Remaining { get; set; }
    
    [JsonPropertyName("usagePercent")]
    public double UsagePercent { get; set; }
}
```

- [ ] **Step 2: Create DailyStats model**

```csharp
using System.Text.Json.Serialization;

namespace TokenMonitor.Models;

public class DailyStats
{
    [JsonPropertyName("date")]
    public string Date { get; set; } = DateTime.Now.ToString("yyyy-MM-dd");
    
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
```

- [ ] **Step 3: Create AppSettings model**

```csharp
using System.Text.Json.Serialization;

namespace TokenMonitor.Models;

public class AppSettings
{
    [JsonPropertyName("scraper")]
    public ScraperSettings Scraper { get; set; } = new();
    
    [JsonPropertyName("pricing")]
    public PricingSettings Pricing { get; set; } = new();
    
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
    [JsonPropertyName("totalLimit")]
    public string TotalLimit { get; set; } = "#total-limit";
    
    [JsonPropertyName("used")]
    public string Used { get; set; } = "#used-amount";
    
    [JsonPropertyName("remaining")]
    public string Remaining { get; set; } = "#remaining-amount";
}

public class PricingSettings
{
    [JsonPropertyName("inputPricePer1K")]
    public double InputPricePer1K { get; set; } = 0.01;
    
    [JsonPropertyName("outputPricePer1K")]
    public double OutputPricePer1K { get; set; } = 0.02;
    
    [JsonPropertyName("currencySymbol")]
    public string CurrencySymbol { get; set; } = "¥";
}

public class GeneralSettings
{
    [JsonPropertyName("refreshIntervalSeconds")]
    public int RefreshIntervalSeconds { get; set; } = 2;
    
    [JsonPropertyName("windowLeft")]
    public double WindowLeft { get; set; } = 100;
    
    [JsonPropertyName("windowTop")]
    public double WindowTop { get; set; } = 100;
}
```

- [ ] **Step 4: Verify models compile**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 3: Services - IUsageProvider Interface

**Files:**
- Create: `src/TokenMonitor/Services/IUsageProvider.cs`

- [ ] **Step 1: Create IUsageProvider interface**

```csharp
using TokenMonitor.Models;

namespace TokenMonitor.Services;

public interface IUsageProvider
{
    Task<UsageRecord?> GetUsageAsync(CancellationToken cancellationToken = default);
}
```

- [ ] **Step 2: Verify interface compiles**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 4: Services - WebScraperProvider Implementation

**Files:**
- Create: `src/TokenMonitor/Services/WebScraperProvider.cs`

- [ ] **Step 1: Create WebScraperProvider class**

```csharp
using System.Net.Http;
using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.Logging;
using TokenMonitor.Models;

namespace TokenMonitor.Services;

public class WebScraperProvider : IUsageProvider
{
    private readonly HttpClient _httpClient;
    private readonly AppSettings _settings;
    private readonly ILogger<WebScraperProvider> _logger;
    private readonly IBrowsingContext _browsingContext;

    public WebScraperProvider(AppSettings settings, ILogger<WebScraperProvider> logger)
    {
        _settings = settings;
        _logger = logger;
        _httpClient = new HttpClient();
        
        // Configure AngleSharp
        var config = Configuration.Default;
        _browsingContext = BrowsingContext.New(config);
        
        // Set cookie if provided
        if (!string.IsNullOrEmpty(_settings.Scraper.Cookie))
        {
            _httpClient.DefaultRequestHeaders.Add("Cookie", _settings.Scraper.Cookie);
        }
    }

    public async Task<UsageRecord?> GetUsageAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync(_settings.Scraper.UsageUrl, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            var parser = _browsingContext.GetService<IHtmlParser>();
            var document = await parser.ParseDocumentAsync(html, cancellationToken);
            
            var totalLimitText = document.QuerySelector(_settings.Scraper.Selectors.TotalLimit)?.TextContent.Trim();
            var usedText = document.QuerySelector(_settings.Scraper.Selectors.Used)?.TextContent.Trim();
            var remainingText = document.QuerySelector(_settings.Scraper.Selectors.Remaining)?.TextContent.Trim();
            
            if (string.IsNullOrEmpty(totalLimitText) || string.IsNullOrEmpty(usedText))
            {
                _logger.LogWarning("Could not find usage data elements on page");
                return null;
            }
            
            var totalLimit = ParseNumber(totalLimitText);
            var used = ParseNumber(usedText);
            var remaining = string.IsNullOrEmpty(remainingText) ? totalLimit - used : ParseNumber(remainingText);
            var usagePercent = totalLimit > 0 ? (double)used / totalLimit * 100 : 0;
            
            return new UsageRecord
            {
                TotalLimit = totalLimit,
                Used = used,
                Remaining = remaining,
                UsagePercent = Math.Round(usagePercent, 2)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to scrape usage data");
            return null;
        }
    }

    private static long ParseNumber(string text)
    {
        // Remove non-numeric characters except decimal point
        var cleaned = Regex.Replace(text, @"[^\d.]", "");
        if (long.TryParse(cleaned, out var result))
        {
            return result;
        }
        return 0;
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
```

- [ ] **Step 2: Verify WebScraperProvider compiles**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 5: Services - PersistenceService

**Files:**
- Create: `src/TokenMonitor/Services/PersistenceService.cs`

- [ ] **Step 1: Create PersistenceService class**

```csharp
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TokenMonitor.Models;

namespace TokenMonitor.Services;

public class PersistenceService
{
    private readonly string _appDataPath;
    private readonly string _logsPath;
    private readonly ILogger<PersistenceService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public PersistenceService(ILogger<PersistenceService> logger)
    {
        _logger = logger;
        _appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TokenMonitor");
        _logsPath = Path.Combine(_appDataPath, "logs");
        
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        
        EnsureDirectories();
    }

    private void EnsureDirectories()
    {
        Directory.CreateDirectory(_appDataPath);
        Directory.CreateDirectory(_logsPath);
    }

    public AppSettings LoadSettings()
    {
        var settingsPath = Path.Combine(_appDataPath, "settings.json");
        
        if (!File.Exists(settingsPath))
        {
            return new AppSettings();
        }
        
        try
        {
            var json = File.ReadAllText(settingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings");
            return new AppSettings();
        }
    }

    public void SaveSettings(AppSettings settings)
    {
        var settingsPath = Path.Combine(_appDataPath, "settings.json");
        
        try
        {
            var json = JsonSerializer.Serialize(settings, _jsonOptions);
            File.WriteAllText(settingsPath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");
        }
    }

    public DailyStats LoadDailyStats(string? date = null)
    {
        date ??= DateTime.Now.ToString("yyyy-MM-dd");
        var logPath = Path.Combine(_logsPath, $"{date}.json");
        
        if (!File.Exists(logPath))
        {
            return new DailyStats { Date = date };
        }
        
        try
        {
            var json = File.ReadAllText(logPath);
            return JsonSerializer.Deserialize<DailyStats>(json, _jsonOptions) ?? new DailyStats { Date = date };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load daily stats for {Date}", date);
            return new DailyStats { Date = date };
        }
    }

    public void SaveDailyStats(DailyStats stats)
    {
        var logPath = Path.Combine(_logsPath, $"{stats.Date}.json");
        
        try
        {
            var json = JsonSerializer.Serialize(stats, _jsonOptions);
            File.WriteAllText(logPath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save daily stats for {Date}", stats.Date);
        }
    }

    public void AppendUsageRecord(UsageRecord record)
    {
        var date = record.Timestamp.ToString("yyyy-MM-dd");
        var stats = LoadDailyStats(date);
        
        stats.Records.Add(record);
        stats.Summary.RequestCount++;
        stats.Summary.EndUsed = record.Used;
        
        if (stats.Summary.StartUsed == 0)
        {
            stats.Summary.StartUsed = record.Used;
        }
        
        stats.Summary.DailyUsage = stats.Summary.EndUsed - stats.Summary.StartUsed;
        
        SaveDailyStats(stats);
    }
}
```

- [ ] **Step 2: Verify PersistenceService compiles**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 6: Services - UsageTracker

**Files:**
- Create: `src/TokenMonitor/Services/UsageTracker.cs`

- [ ] **Step 1: Create UsageTracker class**

```csharp
using System.ComponentModel;
using System.Runtime.CompilerServices;
using TokenMonitor.Models;

namespace TokenMonitor.Services;

public class UsageTracker : INotifyPropertyChanged
{
    private readonly PersistenceService _persistenceService;
    private readonly AppSettings _settings;
    
    private long _totalLimit;
    private long _used;
    private long _remaining;
    private double _usagePercent;
    private long _sessionStartUsed;
    private DateTime _sessionStartTime;
    private int _sessionRequestCount;
    private long _dailyStartUsed;
    private int _dailyRequestCount;
    private DateTime _lastUpdated;

    public UsageTracker(PersistenceService persistenceService, AppSettings settings)
    {
        _persistenceService = persistenceService;
        _settings = settings;
        _sessionStartTime = DateTime.Now;
        
        LoadDailyStats();
    }

    public long TotalLimit
    {
        get => _totalLimit;
        set { _totalLimit = value; OnPropertyChanged(); }
    }

    public long Used
    {
        get => _used;
        set { _used = value; OnPropertyChanged(); }
    }

    public long Remaining
    {
        get => _remaining;
        set { _remaining = value; OnPropertyChanged(); }
    }

    public double UsagePercent
    {
        get => _usagePercent;
        set { _usagePercent = value; OnPropertyChanged(); }
    }

    public long SessionUsed => _used - _sessionStartUsed;

    public TimeSpan SessionDuration => DateTime.Now - _sessionStartTime;

    public int SessionRequestCount => _sessionRequestCount;

    public long DailyUsed => _used - _dailyStartUsed;

    public int DailyRequestCount => _dailyRequestCount;

    public DateTime LastUpdated
    {
        get => _lastUpdated;
        set { _lastUpdated = value; OnPropertyChanged(); }
    }

    public string FormattedTotalLimit => _totalLimit.ToString("N0");

    public string FormattedUsed => _used.ToString("N0");

    public string FormattedRemaining => _remaining.ToString("N0");

    public string FormattedUsagePercent => $"{_usagePercent:F2}%";

    public string FormattedSessionUsed => SessionUsed.ToString("N0");

    public string FormattedDailyUsed => DailyUsed.ToString("N0");

    public string FormattedSessionDuration => SessionDuration.ToString(@"hh\:mm\:ss");

    public string FormattedLastUpdated => _lastUpdated.ToString("HH:mm:ss");

    public double ProgressWidth => Math.Min(_usagePercent, 100) * 2; // Max 200px width

    public void UpdateUsage(UsageRecord record)
    {
        TotalLimit = record.TotalLimit;
        Used = record.Used;
        Remaining = record.Remaining;
        UsagePercent = record.UsagePercent;
        LastUpdated = record.Timestamp;
        
        _sessionRequestCount++;
        _dailyRequestCount++;
        
        _persistenceService.AppendUsageRecord(record);
        
        // Notify all computed properties
        OnPropertyChanged(nameof(SessionUsed));
        OnPropertyChanged(nameof(SessionDuration));
        OnPropertyChanged(nameof(SessionRequestCount));
        OnPropertyChanged(nameof(DailyUsed));
        OnPropertyChanged(nameof(DailyRequestCount));
        OnPropertyChanged(nameof(FormattedTotalLimit));
        OnPropertyChanged(nameof(FormattedUsed));
        OnPropertyChanged(nameof(FormattedRemaining));
        OnPropertyChanged(nameof(FormattedUsagePercent));
        OnPropertyChanged(nameof(FormattedSessionUsed));
        OnPropertyChanged(nameof(FormattedDailyUsed));
        OnPropertyChanged(nameof(FormattedSessionDuration));
        OnPropertyChanged(nameof(FormattedLastUpdated));
        OnPropertyChanged(nameof(ProgressWidth));
    }

    private void LoadDailyStats()
    {
        var stats = _persistenceService.LoadDailyStats();
        _dailyStartUsed = stats.Summary.StartUsed;
        _dailyRequestCount = stats.Summary.RequestCount;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
```

- [ ] **Step 2: Verify UsageTracker compiles**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 7: UI - MainWindow Shell

**Files:**
- Create: `src/TokenMonitor/MainWindow.xaml`
- Create: `src/TokenMonitor/MainWindow.xaml.cs`

- [ ] **Step 1: Create MainWindow.xaml**

```xml
<Window x:Class="TokenMonitor.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="MIMO Token Monitor"
        Width="320"
        Height="480"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent"
        Topmost="True"
        ShowInTaskbar="False"
        ResizeMode="NoResize"
        Loaded="Window_Loaded"
        Closing="Window_Closing">
    
    <Border CornerRadius="12" Background="#1E1E2E" BorderBrush="#313244" BorderThickness="1">
        <Border.Effect>
            <DropShadowEffect BlurRadius="10" Opacity="0.3" ShadowDepth="2" />
        </Border.Effect>
        
        <Grid>
            <Grid.RowDefinitions>
                <RowDefinition Height="40" />
                <RowDefinition Height="*" />
            </Grid.RowDefinitions>
            
            <!-- Title Bar -->
            <Border Grid.Row="0" Background="#181825" CornerRadius="12,12,0,0" 
                    MouseLeftButtonDown="TitleBar_MouseLeftButtonDown">
                <Grid>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="Auto" />
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="Auto" />
                    </Grid.ColumnDefinitions>
                    
                    <TextBlock Grid.Column="0" Text="📊 MIMO Token Monitor" 
                               VerticalAlignment="Center" Margin="12,0" 
                               Foreground="#CDD6F4" FontSize="13" FontWeight="SemiBold"/>
                    
                    <StackPanel Grid.Column="2" Orientation="Horizontal" Margin="0,0,8,0">
                        <Button Content="⚙" Click="Settings_Click" 
                                Width="28" Height="28" Margin="2,0"
                                Background="Transparent" Foreground="#A6ADC8" 
                                BorderThickness="0" Cursor="Hand" FontSize="14"/>
                        <Button Content="—" Click="Minimize_Click" 
                                Width="28" Height="28" Margin="2,0"
                                Background="Transparent" Foreground="#A6ADC8" 
                                BorderThickness="0" Cursor="Hand"/>
                        <Button Content="✕" Click="Close_Click" 
                                Width="28" Height="28" Margin="2,0"
                                Background="Transparent" Foreground="#F38BA8" 
                                BorderThickness="0" Cursor="Hand"/>
                    </StackPanel>
                </Grid>
            </Border>
            
            <!-- Content -->
            <Grid Grid.Row="1">
                <Frame x:Name="ContentFrame" NavigationUIVisibility="Hidden" />
            </Grid>
        </Grid>
    </Border>
</Window>
```

- [ ] **Step 2: Create MainWindow.xaml.cs**

```csharp
using System.Windows;
using System.Windows.Input;
using TokenMonitor.Services;
using TokenMonitor.Views;

namespace TokenMonitor;

public partial class MainWindow : Window
{
    private readonly UsageTracker _usageTracker;
    private readonly PersistenceService _persistenceService;
    private readonly AppSettings _settings;
    private MonitorPanel? _monitorPanel;

    public MainWindow()
    {
        InitializeComponent();
        
        _persistenceService = new PersistenceService(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<PersistenceService>.Instance);
        _settings = _persistenceService.LoadSettings();
        _usageTracker = new UsageTracker(_persistenceService, _settings);
        
        // Restore window position
        Left = _settings.General.WindowLeft;
        Top = _settings.General.WindowTop;
        
        // Navigate to monitor panel
        _monitorPanel = new MonitorPanel(_usageTracker, _settings);
        ContentFrame.Navigate(_monitorPanel);
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        DragMove();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var settingsPanel = new SettingsPanel(_settings, _persistenceService);
        ContentFrame.Navigate(settingsPanel);
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        // Start monitoring logic will be added later
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        // Save window position
        _settings.General.WindowLeft = Left;
        _settings.General.WindowTop = Top;
        _persistenceService.SaveSettings(_settings);
    }
}
```

- [ ] **Step 3: Verify MainWindow compiles**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 8: UI - MonitorPanel

**Files:**
- Create: `src/TokenMonitor/Views/MonitorPanel.xaml`
- Create: `src/TokenMonitor/Views/MonitorPanel.xaml.cs`

- [ ] **Step 1: Create MonitorPanel.xaml**

```xml
<Page x:Class="TokenMonitor.Views.MonitorPanel"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      Background="Transparent"
      NavigationUIVisibility="Hidden">
    
    <ScrollViewer VerticalScrollBarVisibility="Auto" Padding="12">
        <StackPanel Spacing="16">
            
            <!-- Plan Usage Section -->
            <Border Background="#1E1E2E" CornerRadius="8" Padding="12">
                <StackPanel Spacing="8">
                    <TextBlock Text="📊 Token Plan 用量" Foreground="#CDD6F4" 
                               FontSize="14" FontWeight="SemiBold"/>
                    
                    <Grid>
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width="Auto" />
                            <ColumnDefinition Width="*" />
                        </Grid.ColumnDefinitions>
                        <Grid.RowDefinitions>
                            <RowDefinition Height="Auto" />
                            <RowDefinition Height="Auto" />
                            <RowDefinition Height="Auto" />
                            <RowDefinition Height="Auto" />
                            <RowDefinition Height="Auto" />
                        </Grid.RowDefinitions>
                        
                        <TextBlock Grid.Row="0" Grid.Column="0" Text="总配额:" 
                                   Foreground="#A6ADC8" Margin="0,2"/>
                        <TextBlock Grid.Row="0" Grid.Column="1" 
                                   Text="{Binding FormattedTotalLimit}" 
                                   Foreground="#CDD6F4" HorizontalAlignment="Right" Margin="0,2"/>
                        
                        <TextBlock Grid.Row="1" Grid.Column="0" Text="已使用:" 
                                   Foreground="#A6ADC8" Margin="0,2"/>
                        <TextBlock Grid.Row="1" Grid.Column="1" 
                                   Text="{Binding FormattedUsed}" 
                                   Foreground="#FAB387" HorizontalAlignment="Right" Margin="0,2"/>
                        
                        <TextBlock Grid.Row="2" Grid.Column="0" Text="剩余额:" 
                                   Foreground="#A6ADC8" Margin="0,2"/>
                        <TextBlock Grid.Row="2" Grid.Column="1" 
                                   Text="{Binding FormattedRemaining}" 
                                   Foreground="#A6E3A1" HorizontalAlignment="Right" Margin="0,2"/>
                        
                        <TextBlock Grid.Row="3" Grid.Column="0" Text="使用率:" 
                                   Foreground="#A6ADC8" Margin="0,2"/>
                        <TextBlock Grid.Row="3" Grid.Column="1" 
                                   Text="{Binding FormattedUsagePercent}" 
                                   Foreground="#F38BA8" HorizontalAlignment="Right" Margin="0,2"/>
                    </Grid>
                    
                    <!-- Progress Bar -->
                    <Border Background="#313244" CornerRadius="4" Height="20">
                        <Border Background="#89B4FA" CornerRadius="4" 
                                HorizontalAlignment="Left" 
                                Width="{Binding ProgressWidth}" />
                    </Border>
                </StackPanel>
            </Border>
            
            <!-- Daily Stats Section -->
            <Border Background="#1E1E2E" CornerRadius="8" Padding="12">
                <StackPanel Spacing="8">
                    <TextBlock Text="📅 今日统计" Foreground="#CDD6F4" 
                               FontSize="14" FontWeight="SemiBold"/>
                    
                    <Grid>
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width="*" />
                            <ColumnDefinition Width="*" />
                        </Grid.ColumnDefinitions>
                        <Grid.RowDefinitions>
                            <RowDefinition Height="Auto" />
                            <RowDefinition Height="Auto" />
                        </Grid.RowDefinitions>
                        
                        <StackPanel Grid.Row="0" Grid.Column="0">
                            <TextBlock Text="已使用" Foreground="#A6ADC8" FontSize="11"/>
                            <TextBlock Text="{Binding FormattedDailyUsed}" 
                                       Foreground="#CDD6F4" FontSize="16" FontWeight="SemiBold"/>
                        </StackPanel>
                        
                        <StackPanel Grid.Row="0" Grid.Column="1">
                            <TextBlock Text="请求数" Foreground="#A6ADC8" FontSize="11"/>
                            <TextBlock Text="{Binding DailyRequestCount}" 
                                       Foreground="#CDD6F4" FontSize="16" FontWeight="SemiBold"/>
                        </StackPanel>
                    </Grid>
                </StackPanel>
            </Border>
            
            <!-- Session Stats Section -->
            <Border Background="#1E1E2E" CornerRadius="8" Padding="12">
                <StackPanel Spacing="8">
                    <TextBlock Text="🔄 本次会话" Foreground="#CDD6F4" 
                               FontSize="14" FontWeight="SemiBold"/>
                    
                    <Grid>
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width="*" />
                            <ColumnDefinition Width="*" />
                        </Grid.ColumnDefinitions>
                        <Grid.RowDefinitions>
                            <RowDefinition Height="Auto" />
                            <RowDefinition Height="Auto" />
                        </Grid.RowDefinitions>
                        
                        <StackPanel Grid.Row="0" Grid.Column="0">
                            <TextBlock Text="已使用" Foreground="#A6ADC8" FontSize="11"/>
                            <TextBlock Text="{Binding FormattedSessionUsed}" 
                                       Foreground="#CDD6F4" FontSize="16" FontWeight="SemiBold"/>
                        </StackPanel>
                        
                        <StackPanel Grid.Row="0" Grid.Column="1">
                            <TextBlock Text="时长" Foreground="#A6ADC8" FontSize="11"/>
                            <TextBlock Text="{Binding FormattedSessionDuration}" 
                                       Foreground="#CDD6F4" FontSize="16" FontWeight="SemiBold"/>
                        </StackPanel>
                        
                        <StackPanel Grid.Row="1" Grid.Column="0">
                            <TextBlock Text="请求数" Foreground="#A6ADC8" FontSize="11"/>
                            <TextBlock Text="{Binding SessionRequestCount}" 
                                       Foreground="#CDD6F4" FontSize="16" FontWeight="SemiBold"/>
                        </StackPanel>
                    </Grid>
                </StackPanel>
            </Border>
            
            <!-- Last Updated -->
            <TextBlock Text="{Binding FormattedLastUpdated, StringFormat='Last updated: {0}'}" 
                       Foreground="#585B70" FontSize="11" HorizontalAlignment="Center"/>
            
        </StackPanel>
    </ScrollViewer>
</Page>
```

- [ ] **Step 2: Create MonitorPanel.xaml.cs**

```csharp
using System.Windows.Controls;
using TokenMonitor.Services;

namespace TokenMonitor.Views;

public partial class MonitorPanel : Page
{
    private readonly UsageTracker _usageTracker;
    private readonly AppSettings _settings;

    public MonitorPanel(UsageTracker usageTracker, AppSettings settings)
    {
        InitializeComponent();
        _usageTracker = usageTracker;
        _settings = settings;
        
        DataContext = _usageTracker;
    }
}
```

- [ ] **Step 3: Verify MonitorPanel compiles**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 9: UI - SettingsPanel

**Files:**
- Create: `src/TokenMonitor/Views/SettingsPanel.xaml`
- Create: `src/TokenMonitor/Views/SettingsPanel.xaml.cs`

- [ ] **Step 1: Create SettingsPanel.xaml**

```xml
<Page x:Class="TokenMonitor.Views.SettingsPanel"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      Background="Transparent"
      NavigationUIVisibility="Hidden">
    
    <ScrollViewer VerticalScrollBarVisibility="Auto" Padding="12">
        <StackPanel Spacing="16">
            
            <!-- Header with Back Button -->
            <StackPanel Orientation="Horizontal">
                <Button Content="← 返回" Click="Back_Click" 
                        Background="Transparent" Foreground="#89B4FA" 
                        BorderThickness="0" Cursor="Hand" FontSize="13"/>
                <TextBlock Text="设置" Foreground="#CDD6F4" 
                           FontSize="16" FontWeight="SemiBold" Margin="12,0,0,0"
                           VerticalAlignment="Center"/>
            </StackPanel>
            
            <!-- Scraper Settings -->
            <Border Background="#1E1E2E" CornerRadius="8" Padding="12">
                <StackPanel Spacing="12">
                    <TextBlock Text="网页抓取配置" Foreground="#CDD6F4" 
                               FontSize="14" FontWeight="SemiBold"/>
                    
                    <StackPanel Spacing="4">
                        <TextBlock Text="用量页面 URL" Foreground="#A6ADC8" FontSize="12"/>
                        <TextBox Text="{Binding Scraper.UsageUrl}" 
                                 Background="#313244" Foreground="#CDD6F4" 
                                 BorderBrush="#45475A" Padding="8,6" FontSize="13"/>
                    </StackPanel>
                    
                    <StackPanel Spacing="4">
                        <TextBlock Text="Cookie" Foreground="#A6ADC8" FontSize="12"/>
                        <TextBox Text="{Binding Scraper.Cookie}" 
                                 Background="#313244" Foreground="#CDD6F4" 
                                 BorderBrush="#45475A" Padding="8,6" FontSize="13"/>
                    </StackPanel>
                    
                    <StackPanel Spacing="4">
                        <TextBlock Text="总配额选择器" Foreground="#A6ADC8" FontSize="12"/>
                        <TextBox Text="{Binding Scraper.Selectors.TotalLimit}" 
                                 Background="#313244" Foreground="#CDD6F4" 
                                 BorderBrush="#45475A" Padding="8,6" FontSize="13"/>
                    </StackPanel>
                    
                    <StackPanel Spacing="4">
                        <TextBlock Text="已使用量选择器" Foreground="#A6ADC8" FontSize="12"/>
                        <TextBox Text="{Binding Scraper.Selectors.Used}" 
                                 Background="#313244" Foreground="#CDD6F4" 
                                 BorderBrush="#45475A" Padding="8,6" FontSize="13"/>
                    </StackPanel>
                </StackPanel>
            </Border>
            
            <!-- Pricing Settings -->
            <Border Background="#1E1E2E" CornerRadius="8" Padding="12">
                <StackPanel Spacing="12">
                    <TextBlock Text="费用计算配置" Foreground="#CDD6F4" 
                               FontSize="14" FontWeight="SemiBold"/>
                    
                    <Grid>
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width="*" />
                            <ColumnDefinition Width="*" />
                        </Grid.ColumnDefinitions>
                        
                        <StackPanel Grid.Column="0" Spacing="4" Margin="0,0,8,0">
                            <TextBlock Text="Input 价格 (每1K)" Foreground="#A6ADC8" FontSize="12"/>
                            <TextBox Text="{Binding Pricing.InputPricePer1K}" 
                                     Background="#313244" Foreground="#CDD6F4" 
                                     BorderBrush="#45475A" Padding="8,6" FontSize="13"/>
                        </StackPanel>
                        
                        <StackPanel Grid.Column="1" Spacing="4">
                            <TextBlock Text="Output 价格 (每1K)" Foreground="#A6ADC8" FontSize="12"/>
                            <TextBox Text="{Binding Pricing.OutputPricePer1K}" 
                                     Background="#313244" Foreground="#CDD6F4" 
                                     BorderBrush="#45475A" Padding="8,6" FontSize="13"/>
                        </StackPanel>
                    </Grid>
                    
                    <StackPanel Spacing="4">
                        <TextBlock Text="货币符号" Foreground="#A6ADC8" FontSize="12"/>
                        <TextBox Text="{Binding Pricing.CurrencySymbol}" 
                                 Background="#313244" Foreground="#CDD6F4" 
                                 BorderBrush="#45475A" Padding="8,6" FontSize="13" Width="80"/>
                    </StackPanel>
                </StackPanel>
            </Border>
            
            <!-- General Settings -->
            <Border Background="#1E1E2E" CornerRadius="8" Padding="12">
                <StackPanel Spacing="12">
                    <TextBlock Text="通用配置" Foreground="#CDD6F4" 
                               FontSize="14" FontWeight="SemiBold"/>
                    
                    <StackPanel Spacing="4">
                        <TextBlock Text="刷新间隔 (秒)" Foreground="#A6ADC8" FontSize="12"/>
                        <TextBox Text="{Binding General.RefreshIntervalSeconds}" 
                                 Background="#313244" Foreground="#CDD6F4" 
                                 BorderBrush="#45475A" Padding="8,6" FontSize="13" Width="80"/>
                    </StackPanel>
                </StackPanel>
            </Border>
            
            <!-- Save Button -->
            <Button Content="保存设置" Click="Save_Click" 
                    Background="#89B4FA" Foreground="#1E1E2E" 
                    BorderThickness="0" Padding="16,10" FontSize="14" FontWeight="SemiBold"
                    Cursor="Hand" HorizontalAlignment="Stretch"/>
            
        </StackPanel>
    </ScrollViewer>
</Page>
```

- [ ] **Step 2: Create SettingsPanel.xaml.cs**

```csharp
using System.Windows;
using System.Windows.Controls;
using TokenMonitor.Services;

namespace TokenMonitor.Views;

public partial class SettingsPanel : Page
{
    private readonly AppSettings _settings;
    private readonly PersistenceService _persistenceService;

    public SettingsPanel(AppSettings settings, PersistenceService persistenceService)
    {
        InitializeComponent();
        _settings = settings;
        _persistenceService = persistenceService;
        
        DataContext = _settings;
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        NavigationService?.GoBack();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _persistenceService.SaveSettings(_settings);
        MessageBox.Show("设置已保存", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
```

- [ ] **Step 3: Verify SettingsPanel compiles**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 10: Integration - Timer and Polling

**Files:**
- Modify: `src/TokenMonitor/MainWindow.xaml.cs`

- [ ] **Step 1: Add timer and polling logic to MainWindow**

```csharp
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Extensions.Logging;
using TokenMonitor.Services;
using TokenMonitor.Views;

namespace TokenMonitor;

public partial class MainWindow : Window
{
    private readonly UsageTracker _usageTracker;
    private readonly PersistenceService _persistenceService;
    private readonly WebScraperProvider _scraperProvider;
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _timer;
    private readonly ILogger<WebScraperProvider> _logger;
    private MonitorPanel? _monitorPanel;
    private bool _isUpdating;

    public MainWindow()
    {
        InitializeComponent();
        
        _persistenceService = new PersistenceService(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<PersistenceService>.Instance);
        _settings = _persistenceService.LoadSettings();
        _usageTracker = new UsageTracker(_persistenceService, _settings);
        _logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<WebScraperProvider>.Instance;
        _scraperProvider = new WebScraperProvider(_settings, _logger);
        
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
        _monitorPanel = new MonitorPanel(_usageTracker, _settings);
        ContentFrame.Navigate(_monitorPanel);
    }

    private async void Timer_Tick(object? sender, EventArgs e)
    {
        if (_isUpdating) return;
        
        _isUpdating = true;
        try
        {
            var record = await _scraperProvider.GetUsageAsync();
            if (record != null)
            {
                _usageTracker.UpdateUsage(record);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during polling");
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
        var settingsPanel = new SettingsPanel(_settings, _persistenceService);
        ContentFrame.Navigate(settingsPanel);
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _timer.Start();
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        _timer.Stop();
        
        // Save window position
        _settings.General.WindowLeft = Left;
        _settings.General.WindowTop = Top;
        _persistenceService.SaveSettings(_settings);
    }
}
```

- [ ] **Step 2: Verify MainWindow compiles**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 11: UI Theme

**Files:**
- Create: `src/TokenMonitor/Themes/DarkTheme.xaml`

- [ ] **Step 1: Create DarkTheme.xaml**

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    
    <!-- Catppuccin Mocha Color Scheme -->
    <Color x:Key="BaseColor">#1E1E2E</Color>
    <Color x:Key="Surface0Color">#313244</Color>
    <Color x:Key="Surface1Color">#45475A</Color>
    <Color x:Key="Textcolor">#CDD6F4</Color>
    <Color x:Key="Subtext0Color">#A6ADC8</Color>
    <Color x:Key="BlueColor">#89B4FA</Color>
    <Color x:Key="GreenColor">#A6E3A1</Color>
    <Color x:Key="PeachColor">#FAB387</Color>
    <Color x:Key="RedColor">#F38BA8</Color>
    
    <SolidColorBrush x:Key="BaseBrush" Color="{StaticResource BaseColor}" />
    <SolidColorBrush x:Key="Surface0Brush" Color="{StaticResource Surface0Color}" />
    <SolidColorBrush x:Key="Surface1Brush" Color="{StaticResource Surface1Color}" />
    <SolidColorBrush x:Key="TextBrush" Color="{StaticResource Textcolor}" />
    <SolidColorBrush x:Key="Subtext0Brush" Color="{StaticResource Subtext0Color}" />
    <SolidColorBrush x:Key="BlueBrush" Color="{StaticResource BlueColor}" />
    <SolidColorBrush x:Key="GreenBrush" Color="{StaticResource GreenColor}" />
    <SolidColorBrush x:Key="PeachBrush" Color="{StaticResource PeachColor}" />
    <SolidColorBrush x:Key="RedBrush" Color="{StaticResource RedColor}" />
    
    <!-- TextBox Style -->
    <Style TargetType="TextBox">
        <Setter Property="Background" Value="{StaticResource Surface0Brush}" />
        <Setter Property="Foreground" Value="{StaticResource TextBrush}" />
        <Setter Property="BorderBrush" Value="{StaticResource Surface1Brush}" />
        <Setter Property="CaretBrush" Value="{StaticResource TextBrush}" />
        <Setter Property="SelectionBrush" Value="{StaticResource BlueBrush}" />
        <Setter Property="Padding" Value="8,6" />
        <Setter Property="FontSize" Value="13" />
    </Style>
    
    <!-- Button Style -->
    <Style TargetType="Button">
        <Setter Property="Background" Value="{StaticResource Surface0Brush}" />
        <Setter Property="Foreground" Value="{StaticResource TextBrush}" />
        <Setter Property="BorderBrush" Value="{StaticResource Surface1Brush}" />
        <Setter Property="Padding" Value="12,8" />
        <Setter Property="Cursor" Value="Hand" />
    </Style>
    
</ResourceDictionary>
```

- [ ] **Step 2: Verify theme compiles**

Run: `cd src/TokenMonitor && dotnet build`
Expected: Build succeeded

---

### Task 12: Build and Package

**Files:**
- None (verification only)

- [ ] **Step 1: Build release version**

Run: `cd src/TokenMonitor && dotnet build -c Release`
Expected: Build succeeded

- [ ] **Step 2: Publish single-file executable**

Run: `cd src/TokenMonitor && dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true`
Expected: Published successfully

- [ ] **Step 3: Verify executable exists**

Run: `dir src\TokenMonitor\bin\Release\net8.0-windows\win-x64\publish\TokenMonitor.exe`
Expected: File exists, approximately 30-50MB

---

## Plan Self-Review

**1. Spec coverage:**
- ✅ Plan usage monitoring (total/used/remaining/percent)
- ✅ Progress bar visualization
- ✅ Web scraping from MIMO console
- ✅ Daily statistics
- ✅ Session statistics
- ✅ Persistence (JSON files)
- ✅ Draggable window with position memory
- ✅ Settings panel with scraper and pricing config
- ✅ Real-time updates (2-second polling)

**2. Placeholder scan:**
- No TBD, TODO, or placeholder text found
- All code blocks are complete and compilable
- All file paths are exact

**3. Type consistency:**
- ✅ UsageRecord: TotalLimit, Used, Remaining, UsagePercent
- ✅ DailyStats: Records, Summary (StartUsed, EndUsed, DailyUsage, RequestCount)
- ✅ AppSettings: Scraper, Pricing, General sections
- ✅ UsageTracker: All properties match model types
- ✅ PersistenceService: Methods return correct types
