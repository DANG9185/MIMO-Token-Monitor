# 日志轮转设计方案

## 概述

解决 `app.log` 文件随时间无限增长的问题。采用按日期轮转策略，保留最近 30 天日志，每月 11 日 0 点自动清理。

## 设计目标

1. 日志文件按日期命名：`app-YYYY-MM-DD.log`
2. 日期变化时自动切换到新文件
3. 每月 11 日 0 点清理超过 30 天的日志
4. 无外部依赖，自包含实现

## 文件结构

```
mimo_runtime/
  logs/
    app-2026-06-08.log
    app-2026-06-07.log
    ...
```

## 核心组件

### FileLoggerProvider

职责：
- 管理日志文件的创建和轮转
- 执行定期清理
- 提供 `ILogger` 实例

关键字段：
- `_logDirectory`：日志目录路径
- `_currentDate`：当前日期
- `_currentWriter`：当前文件句柄
- `_lock`：线程安全锁

### 轮转逻辑

每次 `Log()` 调用时：
1. 获取当前日期
2. 如果日期与 `_currentDate` 不同：
   - 关闭旧 writer
   - 创建新文件 `app-{新日期}.log`
   - 更新 `_currentDate`
3. 写入日志

### 清理逻辑

在 `FileLoggerProvider` 构造函数中执行（应用启动时）：
1. 检查当前日期是否为每月 11 日
2. 如果是，扫描 `_logDirectory` 下所有 `app-*.log` 文件
3. 解析文件名中的日期（格式：`app-YYYY-MM-DD.log`）
4. 删除超过 30 天的文件
5. 捕获异常，清理失败不影响正常运行

> 注：清理仅在应用启动时触发，而非精确的 0 点。对于桌面应用，这是可接受的近似行为。

### 错误处理

| 场景 | 处理方式 |
|------|----------|
| 文件锁定 | 跳过清理，下次重试 |
| 日期解析失败 | 保留文件，不删除 |
| 写入失败 | 回退到 Debug.WriteLine |
| 目录不存在 | 自动创建 |

## 接口变更

无。`FileLoggerProvider` 的公共接口保持不变：

```csharp
public FileLoggerProvider(string logPath)
```

调用方无需修改。

## 依赖

无新增外部依赖。使用现有命名空间：
- `System.IO`
- `System.DateTime`
- `Microsoft.Extensions.Logging`

## 测试要点

1. 日期变化时是否正确切换文件
2. 清理逻辑是否正确删除过期文件
3. 文件锁定时是否优雅降级
4. 并发写入是否线程安全
