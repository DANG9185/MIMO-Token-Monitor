# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 项目概述

MIMO Token Monitor — Windows 桌面悬浮窗应用，用于实时监控小米 MIMO 平台 Token Plan 使用情况。

## 构建命令

```bash
# 构建
dotnet build -c Release

# 发布单文件可执行程序
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true

# 输出位置
src/TokenMonitor/bin/Release/net8.0-windows/win-x64/publish/TokenMonitor.exe
```

构建前需关闭正在运行的 TokenMonitor 进程。无 `.sln` 文件，直接从 `.csproj` 构建。

## 技术栈

- .NET 8 + WPF (`net8.0-windows`)
- `System.Text.Json` (v8.0.4) — JSON 解析
- `Microsoft.Extensions.Logging` (v8.0.0) + 自定义 `FileLoggerProvider`
- Windows DPAPI (`ProtectedData`) — Cookie 加密存储

## 架构

### 数据流

`MainWindow` 使用 `DispatcherTimer` 轮询（默认 30 秒），调用 `WebScraperProvider.GetUsageAsync()` 从 `https://platform.xiaomimimo.com/api/v1/tokenPlan/usage` 获取数据，经 `UsageTracker.UpdateUsage()` 更新所有计算状态（已用、剩余、百分比、会话统计、每日统计、价格计算）。

### 核心模块

| 模块 | 职责 |
|------|------|
| `MainWindow.xaml.cs` | 主窗口，协调所有服务，管理 Frame 导航 |
| `Services/WebScraperProvider.cs` | 调用 MIMO API 获取用量数据 |
| `Services/UsageTracker.cs` | 实现 `INotifyPropertyChanged`，作为 `DataContext` 直接绑定 UI |
| `Services/PersistenceService.cs` | 加载/保存设置（DPAPI 加密 Cookie），管理每日 JSON 日志（缓冲写入：60 条或 60 秒刷新） |
| `Models/AppSettings.cs` | 嵌套配置：`ScraperSettings`（URL、Cookie）+ `GeneralSettings`（刷新间隔、窗口位置、价格、货币） |

### UI 层

- **Code-behind 模式**（非 MVVM），`UsageTracker` 直接作为 `DataContext`
- Frame 导航切换 `MonitorPanel` 和 `SettingsPanel`
- `DarkTheme.xaml` 定义 Catppuccin Mocha 暗色主题
- 所有界面文本为中文

### 持久化

- 设置文件：`%APPDATA%/TokenMonitor/settings.json`（Cookie 以 `DPAPI:` 前缀加密存储）
- 每日日志：`mimo_runtime/` 目录下的 JSON 文件

## API 响应格式

```json
{
  "code": 0,
  "data": {
    "usage": {
      "items": [
        {
          "name": "plan_total_token",
          "used": 229291163,
          "limit": 1600000000,
          "percent": 0.14
        }
      ]
    }
  }
}
```

## 注意事项

- Cookie 会过期，需定期在设置面板更新
- `UsageTracker` 使用 `_isUpdating` 标志防止并发轮询重入
