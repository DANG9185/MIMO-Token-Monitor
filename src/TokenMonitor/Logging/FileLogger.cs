using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Microsoft.Extensions.Logging;

namespace TokenMonitor.Logging;

public class FileLoggerProvider : ILoggerProvider
{
    private readonly string _logDirectory;
    private readonly object _lock = new();
    private StreamWriter? _currentWriter;
    private DateTime _currentDate;

    public FileLoggerProvider(string logPath)
    {
        // 从路径中提取目录，或直接使用目录路径
        _logDirectory = Directory.Exists(logPath) && !Path.HasExtension(logPath)
            ? logPath
            : Path.GetDirectoryName(logPath) ?? logPath;

        Directory.CreateDirectory(_logDirectory);

        // 启动时执行清理（每月 11 日）
        TryCleanupOldLogs();

        // 初始化当前日期和 writer
        _currentDate = DateTime.Now.Date;
        _currentWriter = CreateWriter(_currentDate);
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new FileLogger(this, categoryName);
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _currentWriter?.Dispose();
            _currentWriter = null;
        }
    }

    internal void WriteLog(string logEntry)
    {
        lock (_lock)
        {
            try
            {
                var today = DateTime.Now.Date;
                if (today != _currentDate)
                {
                    // 日期变化，轮转文件
                    _currentWriter?.Dispose();
                    _currentDate = today;
                    _currentWriter = CreateWriter(today);
                }

                _currentWriter?.WriteLine(logEntry);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"FileLogger error: {ex.Message}");
            }
        }
    }

    private StreamWriter CreateWriter(DateTime date)
    {
        var fileName = $"app-{date:yyyy-MM-dd}.log";
        var filePath = Path.Combine(_logDirectory, fileName);
        return new StreamWriter(filePath, append: true) { AutoFlush = true };
    }

    private void TryCleanupOldLogs()
    {
        try
        {
            // 仅在每月 11 日执行清理
            if (DateTime.Now.Day != 11)
                return;

            var cutoffDate = DateTime.Now.Date.AddDays(-30);
            var files = Directory.GetFiles(_logDirectory, "app-*.log");

            foreach (var file in files)
            {
                try
                {
                    var fileName = Path.GetFileNameWithoutExtension(file);
                    // 解析 app-YYYY-MM-DD 格式
                    if (fileName.Length >= 14 && fileName.StartsWith("app-"))
                    {
                        var dateStr = fileName.Substring(4, 10);
                        if (DateTime.TryParseExact(dateStr, "yyyy-MM-dd",
                                CultureInfo.InvariantCulture, DateTimeStyles.None, out var fileDate))
                        {
                            if (fileDate < cutoffDate)
                            {
                                File.Delete(file);
                                Debug.WriteLine($"Cleaned up old log: {file}");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 单个文件清理失败不影响其他文件
                    Debug.WriteLine($"Failed to cleanup log file {file}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            // 清理整体失败不影响正常运行
            Debug.WriteLine($"Log cleanup failed: {ex.Message}");
        }
    }
}

public class FileLogger : ILogger
{
    private readonly FileLoggerProvider _provider;
    private readonly string _categoryName;

    public FileLogger(FileLoggerProvider provider, string categoryName)
    {
        _provider = provider;
        _categoryName = categoryName;
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        try
        {
            var message = formatter(state, exception);
            var logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{logLevel}] {_categoryName}: {message}";

            if (exception != null)
                logEntry += $"\n{exception}";

            _provider.WriteLog(logEntry);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"FileLogger error: {ex.Message}");
        }
    }
}
