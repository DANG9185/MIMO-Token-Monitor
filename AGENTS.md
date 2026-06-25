# MIMO Token Monitor

Windows 桌面悬浮窗应用，用于实时监控 MIMO Token Plan 的使用情况。

## 技术栈

- **框架**: .NET 8 + WPF
- **平台**: Windows 10/11 (x64)
- **发布方式**: 单文件便携版 (self-contained)

## 构建命令

```bash
# 构建
dotnet build -c Release

# 发布单文件可执行程序
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true

# 输出位置
src/TokenMonitor/bin/Release/net8.0-windows/win-x64/publish/TokenMonitor.exe
```

## 核心文件

| 文件 | 说明 |
|------|------|
| `src/TokenMonitor/MainWindow.xaml` | 主窗口 UI |
| `src/TokenMonitor/MainWindow.xaml.cs` | 主窗口逻辑 |
| `src/TokenMonitor/Services/WebScraperProvider.cs` | API 数据获取 |
| `src/TokenMonitor/Services/UsageTracker.cs` | 用量统计 |
| `src/TokenMonitor/Services/PersistenceService.cs` | 持久化存储 |
| `src/TokenMonitor/Models/AppSettings.cs` | 设置模型 |

## API 端点

```
https://platform.xiaomimimo.com/api/v1/tokenPlan/usage
```

响应格式:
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

## 配置文件位置

```
%APPDATA%/TokenMonitor/settings.json
```

## 功能清单

- [x] 实时监控 Token Plan 用量 (每 2 秒刷新)
- [x] API 直接调用获取数据
- [x] 使用率进度条可视化
- [x] 每日统计和会话统计
- [x] JSON 文件持久化
- [x] 可拖拽悬浮窗 (位置记忆)
- [x] 可调整窗口大小
- [x] 置顶按钮
- [x] 设置面板 (Cookie、总价格、货币符号)
- [x] 价格计算 (根据使用率)

## 开发注意事项

1. 构建前需关闭正在运行的 TokenMonitor 进程
2. Cookie 会过期，需要定期更新
3. 使用 AngleSharp 解析 HTML (备用方案)
4. 主要数据源是 JSON API
