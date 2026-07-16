using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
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

    private readonly List<UsageRecord> _pendingRecords = new();
    private DateTime _lastFlushTime = DateTime.UtcNow;
    private const int FlushRecordThreshold = 60;
    private static readonly TimeSpan FlushInterval = TimeSpan.FromSeconds(60);

    public PersistenceService(ILogger<PersistenceService> logger)
    {
        _logger = logger;
        _appDataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mimo_runtime");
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
            var settings = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions) ?? new AppSettings();

            if (settings.Scraper.Cookie.StartsWith("DPAPI:"))
            {
                settings.Scraper.Cookie = DecryptCookie(settings.Scraper.Cookie);
            }

            return settings;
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
            var clone = JsonSerializer.Deserialize<AppSettings>(
                JsonSerializer.Serialize(settings, _jsonOptions), _jsonOptions)!;

            if (!string.IsNullOrEmpty(clone.Scraper.Cookie))
            {
                clone.Scraper.Cookie = EncryptCookie(clone.Scraper.Cookie);
            }

            var json = JsonSerializer.Serialize(clone, _jsonOptions);
            File.WriteAllText(settingsPath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");
        }
    }

    private static string EncryptCookie(string cookie)
    {
        var plainBytes = Encoding.UTF8.GetBytes(cookie);
        var encryptedBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);
        return "DPAPI:" + Convert.ToBase64String(encryptedBytes);
    }

    private static string DecryptCookie(string encryptedCookie)
    {
        var base64 = encryptedCookie["DPAPI:".Length..];
        var encryptedBytes = Convert.FromBase64String(base64);
        var plainBytes = ProtectedData.Unprotect(encryptedBytes, null, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(plainBytes);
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
        _pendingRecords.Add(record);
        FlushIfNeeded(record);
    }

    private void FlushIfNeeded(UsageRecord latestRecord)
    {
        var elapsed = DateTime.UtcNow - _lastFlushTime;
        if (_pendingRecords.Count >= FlushRecordThreshold || elapsed >= FlushInterval)
        {
            Flush();
        }
    }

    public void Flush()
    {
        if (_pendingRecords.Count == 0) return;

        var recordsToFlush = _pendingRecords.ToArray();
        _pendingRecords.Clear();
        _lastFlushTime = DateTime.UtcNow;

        foreach (var dateGroup in recordsToFlush.GroupBy(record => record.Timestamp.ToLocalTime().ToString("yyyy-MM-dd")))
        {
            var stats = LoadDailyStats(dateGroup.Key);

            foreach (var record in dateGroup)
            {
                var isFirstRecord = stats.Records.Count == 0;
                stats.Records.Add(record);
                stats.Summary.RequestCount++;
                stats.Summary.EndUsed = record.Used;

                if (isFirstRecord)
                {
                    stats.Summary.StartUsed = record.Used;
                }
            }

            stats.Summary.DailyUsage = Math.Max(0, stats.Summary.EndUsed - stats.Summary.StartUsed);
            SaveDailyStats(stats);
        }
    }
}
