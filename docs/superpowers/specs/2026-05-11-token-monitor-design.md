# MIMO Token Monitor - 设计文档

## 概述

MIMO Token Monitor 是一个 Windows 桌面悬浮窗应用，用于实时监控 MIMO Token Plan 的配额使用情况。采用 API 轮询模式，每 2 秒刷新数据，支持费用计算、每日统计、会话统计和持久化日志。

**监控目标：**
- Token Plan 总配额（如 1,600,000,000 tokens）
- 已使用量
- 剩余额度
- 使用百分比
- 已用价格（根据总价格计算）

## 技术选型

- **框架**：.NET 8 + WPF
- **平台**：Windows 10/11（x64）
- **发布方式**：单文件便携版（self-contained，约 155 MB）
- **数据持久化**：JSON 文件（%APPDATA%/TokenMonitor/）
- **HTTP 客户端**：HttpClient
- **JSON 解析**：System.Text.Json

## 项目结构

```
token-monitor-2605/
├── TokenMonitor.sln
├── src/
│   └── TokenMonitor/
│       ├── TokenMonitor.csproj
│       ├── App.xaml / App.xaml.cs
│       ├── MainWindow.xaml / MainWindow.xaml.cs
│       ├── Views/
│       │   ├── MonitorPanel.xaml / .cs
│       │   └── SettingsPanel.xaml / .cs
│       ├── Services/
│       │   ├── IUsageProvider.cs
│       │   ├── WebScraperProvider.cs
│       │   ├── UsageTracker.cs
│       │   └── PersistenceService.cs
│       ├── Models/
│       │   ├── UsageRecord.cs
│       │   ├── DailyStats.cs
│       │   └── AppSettings.cs
│       └── Themes/
│           └── DarkTheme.xaml
├── AGENTS.md
└── docs/
    └── superpowers/
        ├── specs/
        │   └── 2026-05-11-token-monitor-design.md
        └── plans/
            └── 2026-05-11-token-monitor.md
```

## API 端点

```
GET https://platform.xiaomimimo.com/api/v1/tokenPlan/usage
```

**请求头：**
- Cookie: 包含 serviceToken 等认证信息
- accept: */*
- x-timezone: Asia/Shanghai

**响应格式：**
```json
{
  "code": 0,
  "message": "",
  "data": {
    "monthUsage": {
      "percent": 0.14,
      "items": [
        {
          "name": "month_total_token",
          "used": 229291163,
          "limit": 1600000000,
          "percent": 0.14
        }
      ]
    },
    "usage": {
      "percent": 0.14,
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

## UI 设计

### 主悬浮窗（MainWindow）

- 无边框窗口，AlwaysOnTop
- 圆角半透明暗色背景
- 标题栏：应用名 + 置顶/设置/最小化/关闭按钮
- 点击标题栏可拖拽，关闭时自动保存位置
- 可调整窗口大小（右下角手柄）

### 监控面板（MonitorPanel）

显示内容：
- Token Plan 用量（总配额、已使用、剩余额、使用率、已用价格）
- 使用率进度条
- 今日统计（已使用、请求数）
- 本次会话（已使用、时长、请求数）
- 最后更新时间

### 设置面板（SettingsPanel）

配置项：
- 用量页面 URL
- Cookie（认证信息）
- 用量显示选择器
- 刷新间隔（秒）
- Token Plan 总价格
- 货币符号

## 数据流

### 应用启动流程

1. 加载设置（AppSettings.json）
2. 恢复窗口位置
3. 加载今日统计（logs/YYYY-MM-DD.json）
4. 启动定时器（每 2 秒）
5. 显示悬浮窗

### 数据采集循环

```
定时器触发（每 2 秒）
    ↓
WebScraperProvider.GetUsageAsync()
    ↓
调用 MIMO API 获取使用数据
    ↓
解析 JSON 响应
    ↓
UsageTracker.UpdateUsage()
- 更新 Plan 用量数据
- 计算使用百分比
- 计算已用价格
- 更新今日统计
- 更新会话统计
    ↓
PersistenceService.AppendLog()
- 追加写入 logs/YYYY-MM-DD.json
    ↓
UI 刷新（数据绑定）
```

## 持久化

### 文件位置

```
%APPDATA%/TokenMonitor/
├── settings.json
├── app.log
├── debug_api.json
└── logs/
    ├── 2026-05-11.json
    └── ...
```

### settings.json 格式

```json
{
  "scraper": {
    "usageUrl": "https://platform.xiaomimimo.com/api/v1/tokenPlan/usage",
    "cookie": "...",
    "selectors": {
      "usageFigure": ".Part1_usageFigure__bc0f900c"
    }
  },
  "general": {
    "refreshIntervalSeconds": 2,
    "windowLeft": 100,
    "windowTop": 100,
    "totalPrice": 299,
    "currencySymbol": "¥"
  }
}
```

### 每日日志格式

```json
{
  "date": "2026-05-11",
  "records": [
    {
      "timestamp": "2026-05-11T14:32:15+08:00",
      "totalLimit": 1600000000,
      "used": 229291163,
      "remaining": 1370708837,
      "usagePercent": 14.33
    }
  ],
  "summary": {
    "startUsed": 228025759,
    "endUsed": 229291163,
    "dailyUsage": 1265404,
    "requestCount": 156
  }
}
```

## 功能清单

| 功能 | 描述 | 状态 |
|------|------|------|
| Token Plan 用量监控 | 实时显示总量/已用/剩余/使用率 | ✅ |
| 使用率进度条 | 可视化显示配额使用进度 | ✅ |
| 价格计算 | 根据总价格和使用率计算已用价格 | ✅ |
| API 直接调用 | 调用 MIMO JSON API 获取数据 | ✅ |
| 每日统计 | 自动按日期分隔统计 | ✅ |
| 会话统计 | 本次启动后的累计用量 | ✅ |
| 持久化 | 用量日志追加写入，关闭重开数据不丢失 | ✅ |
| 可拖拽 | 点击标题栏拖动位置，关闭时自动记忆位置 | ✅ |
| 可调整大小 | 拖动窗口边缘调整大小 | ✅ |
| 置顶按钮 | 切换窗口是否始终置于顶部 | ✅ |
| 设置面板 | 修改 Cookie、总价格、货币符号等 | ✅ |

## 开发注意事项

1. 构建前需关闭正在运行的 TokenMonitor 进程
2. Cookie 会过期，需要定期更新
3. 主要数据源是 JSON API（非 HTML 抓取）
4. 窗口使用 AllowsTransparency=True 实现圆角效果
