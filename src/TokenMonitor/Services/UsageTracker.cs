using System;
using System.ComponentModel;
using System.Net;
using System.Runtime.CompilerServices;
using TokenMonitor.Models;

namespace TokenMonitor.Services;

public class UsageTracker : INotifyPropertyChanged
{
    private readonly PersistenceService _persistenceService;

    private long _totalLimit;
    private long _used;
    private long _remaining;
    private double _usagePercent;
    private long _sessionStartUsed;
    private DateTime _sessionStartTime;
    private int _sessionRequestCount;
    private long _dailyStartUsed;
    private int _dailyRequestCount;
    private DateTime _dailyDate;
    private bool _dailyBaselineInitialized;
    private bool _sessionBaselineInitialized;
    private DateTime _lastUpdated;
    private double _totalPrice;
    private string _currencySymbol = "¥";
    private string _dataSourceStatus = "等待";
    private string _dataSourceTooltip = "正在等待首次刷新";
    private string _dataSourceColor = "#F9E2AF";

    // Cookie 警告状态
    private string _cookieWarningMessage = string.Empty;
    private bool _isCookieWarningVisible;

    public UsageTracker(PersistenceService persistenceService)
    {
        _persistenceService = persistenceService;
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

    public long SessionUsed => Math.Max(0, _used - _sessionStartUsed);

    public TimeSpan SessionDuration => DateTime.Now - _sessionStartTime;

    public int SessionRequestCount => _sessionRequestCount;

    public long DailyUsed => Math.Max(0, _used - _dailyStartUsed);

    public int DailyRequestCount => _dailyRequestCount;

    public DateTime LastUpdated
    {
        get => _lastUpdated;
        set { _lastUpdated = value; OnPropertyChanged(); }
    }

    public string FormattedTotalLimit => _totalLimit.ToString("N0");

    public string FormattedUsed => _used.ToString("N0");

    public string FormattedRemaining => _remaining.ToString("N0");

    public string CompactUsed => FormatCompact(_used);

    public string CompactRemaining => FormatCompact(_remaining);

    public string FormattedUsagePercent => $"{_usagePercent:F2}%";

    public string FormattedSessionUsed => SessionUsed.ToString("N0");

    public string FormattedDailyUsed => DailyUsed.ToString("N0");

    public string FormattedSessionDuration => SessionDuration.ToString(@"hh\:mm\:ss");

    public string FormattedLastUpdated => _lastUpdated.ToString("HH:mm:ss");

    public double ProgressWidth => Math.Min(_usagePercent, 100) * 4.6; // Fill available width

    public double CompactProgressWidth => Math.Min(_usagePercent, 100) * 0.69;

    public string DataSourceStatus
    {
        get => _dataSourceStatus;
        private set { _dataSourceStatus = value; OnPropertyChanged(); }
    }

    public string DataSourceTooltip
    {
        get => _dataSourceTooltip;
        private set { _dataSourceTooltip = value; OnPropertyChanged(); }
    }

    public string DataSourceColor
    {
        get => _dataSourceColor;
        private set { _dataSourceColor = value; OnPropertyChanged(); }
    }

    public double UsedPrice => _totalPrice > 0 ? _totalPrice * _usagePercent / 100 : 0;

    public string FormattedUsedPrice => _totalPrice > 0 ? $"{_currencySymbol}{UsedPrice:F2}" : "-";

    public string FormattedTotalPrice => _totalPrice > 0 ? $"{_currencySymbol}{_totalPrice:F2}" : "-";

    // Cookie 警告属性
    public string CookieWarningMessage
    {
        get => _cookieWarningMessage;
        private set { _cookieWarningMessage = value; OnPropertyChanged(); }
    }

    public bool IsCookieWarningVisible
    {
        get => _isCookieWarningVisible;
        private set { _isCookieWarningVisible = value; OnPropertyChanged(); }
    }

    public void UpdateTotalPrice(double totalPrice, string currencySymbol)
    {
        _totalPrice = totalPrice;
        _currencySymbol = currencySymbol;
        OnPropertyChanged(nameof(FormattedTotalPrice));
        OnPropertyChanged(nameof(UsedPrice));
        OnPropertyChanged(nameof(FormattedUsedPrice));
    }

    public void ShowCookieWarning(HttpStatusCode? statusCode)
    {
        var statusText = statusCode switch
        {
            HttpStatusCode.Unauthorized => "401 未授权",
            HttpStatusCode.Forbidden => "403 禁止访问",
            _ => statusCode?.ToString() ?? "未知错误"
        };

        CookieWarningMessage = $"⚠ Cookie 已失效 ({statusText})，请更新";
        IsCookieWarningVisible = true;
    }

    public void ShowAuthenticationWarning(string message)
    {
        CookieWarningMessage = $"⚠ {message}";
        IsCookieWarningVisible = true;
    }

    public void SetDataSourceStatus(string status, string tooltip, string color)
    {
        DataSourceStatus = status;
        DataSourceTooltip = tooltip;
        DataSourceColor = color;
    }

    public void ClearCookieWarning()
    {
        if (IsCookieWarningVisible)
        {
            IsCookieWarningVisible = false;
            CookieWarningMessage = string.Empty;
        }
    }

    public void UpdateUsage(UsageRecord record)
    {
        var recordDate = record.Timestamp.ToLocalTime().Date;
        EnsureDailyPeriod(recordDate, record.Used);

        if (!_sessionBaselineInitialized)
        {
            _sessionStartUsed = record.Used;
            _sessionBaselineInitialized = true;
        }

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
        OnPropertyChanged(nameof(CompactUsed));
        OnPropertyChanged(nameof(CompactRemaining));
        OnPropertyChanged(nameof(FormattedUsagePercent));
        OnPropertyChanged(nameof(FormattedSessionUsed));
        OnPropertyChanged(nameof(FormattedDailyUsed));
        OnPropertyChanged(nameof(FormattedSessionDuration));
        OnPropertyChanged(nameof(FormattedLastUpdated));
        OnPropertyChanged(nameof(ProgressWidth));
        OnPropertyChanged(nameof(CompactProgressWidth));
        OnPropertyChanged(nameof(UsedPrice));
        OnPropertyChanged(nameof(FormattedUsedPrice));
    }

    private void LoadDailyStats()
    {
        _dailyDate = DateTime.Today;
        var stats = _persistenceService.LoadDailyStats();
        _dailyStartUsed = stats.Summary.StartUsed;
        _dailyRequestCount = stats.Summary.RequestCount;
        _dailyBaselineInitialized = stats.Records.Count > 0;
    }

    private void EnsureDailyPeriod(DateTime recordDate, long currentUsed)
    {
        if (recordDate != _dailyDate)
        {
            _persistenceService.Flush();
            _dailyDate = recordDate;
            var stats = _persistenceService.LoadDailyStats(recordDate.ToString("yyyy-MM-dd"));
            _dailyStartUsed = stats.Summary.StartUsed;
            _dailyRequestCount = stats.Summary.RequestCount;
            _dailyBaselineInitialized = stats.Records.Count > 0;
        }

        if (!_dailyBaselineInitialized)
        {
            _dailyStartUsed = currentUsed;
            _dailyBaselineInitialized = true;
        }
    }

    private static string FormatCompact(long value)
    {
        var absolute = Math.Abs((double)value);
        return absolute switch
        {
            >= 1_000_000_000 => $"{value / 1_000_000_000d:0.##}B",
            >= 1_000_000 => $"{value / 1_000_000d:0.##}M",
            >= 1_000 => $"{value / 1_000d:0.##}K",
            _ => value.ToString("N0")
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
