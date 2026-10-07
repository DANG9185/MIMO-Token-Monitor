# MIMO Token Monitor

Windows 桌面悬浮窗，用于查看 Xiaomi MiMo Token Plan 用量。

**状态：2026-10-07 已完成本轮整理，暂时暂停新增开发。** 验证与保留事项见 [收尾记录](docs/closeout.md)，恢复开发流程见 [计划](docs/plan.md)。

## 当前功能

- 默认 515 × 30 WPF 逻辑像素的紧凑悬浮窗；拖动、位置记忆、置顶、最小化和详情展开。
- 显示使用率、累计用量、剩余量、估算已用费用和数据源状态。
- 会话与每日统计按首次成功采样建立基线，每日按本地日期分组；采样次数不代表 API 请求计费次数。
- 默认每 30 秒刷新，启动立即尝试取数；设置界面支持 5–3600 秒刷新间隔、套餐总价与货币符号。
- 内置 WebView2 登录，复用本应用的登录会话，通过 HttpClient 调用 JSON API；手动 Cookie 为失败时的兜底。
- JSON 持久化、Cookie DPAPI 加密及按日应用日志。

## 环境与构建

Windows x64，项目目标为 `.NET 10 + WPF`（`net10.0-windows`）。开发需要 .NET 10 SDK；运行需要 Microsoft Edge WebView2 Runtime。自包含发布带有 .NET 运行时，但 WebView2 Runtime 仍需单独安装。

构建前退出正在运行的 TokenMonitor，以免可执行文件被占用。仓库没有解决方案文件，从根目录指定项目：

```powershell
dotnet build src/TokenMonitor/TokenMonitor.csproj -c Debug
dotnet build src/TokenMonitor/TokenMonitor.csproj -c Release
dotnet publish src/TokenMonitor/TokenMonitor.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true
```

也可执行根目录的 `build.ps1` 或 `build.bat`，脚本会构建 Release 并发布。产物位于：

```text
src/TokenMonitor/bin/Release/net10.0-windows/win-x64/publish/TokenMonitor.exe
```

将发布目录复制到可写的位置后运行 `TokenMonitor.exe`。保持发布目录内容完整；不将本地产物、账号数据或日志上传仓库。本次不创建 GitHub Release。

## 首次运行与数据

在设置中点击登录 MiMo，完成登录后返回监控窗口。若 WebView2 不可用，可在设置中输入本人有效 Cookie 作为兜底。刷新失败时按状态提示重新登录或检查网络，不将空数据显示为成功取数。

- 配置：**程序目录**下 `mimo_runtime/settings.json`，不是 `%APPDATA%`。
- 每日统计：`mimo_runtime/logs/YYYY-MM-DD.json`。
- 应用日志：`mimo_runtime/logs/app-YYYY-MM-DD.log`。应用在每月 11 日启动时尝试清理超过 30 天的应用日志；不是每天清理，不清理统计 JSON。
- WebView2 会话：`%LOCALAPPDATA%/TokenMonitor/WebView2`，同一 Windows 用户下的程序实例共享此会话目录。
- Cookie 使用 Windows 当前用户 DPAPI 加密；复制配置到其他用户/机器后需要重新认证。不要提交配置、浏览器会话或凭据。

更新或迁移程序前备份 `mimo_runtime`，保持原有数据；退出程序后再复制文件。无需读取外部浏览器的 Cookie 数据库。

## 统计与限制

费用为套餐总价 × 使用率，仅供估算。每日和会话用量是已观察到的累计计数差，无法补回程序未运行期间的精确时间分布；首次采样前的当天用量不属于新建基线的增量。套餐计数重置时负差值被限制为 0，不能保证跨套餐累计统计。

需要有效 MIMO 登录、网络与可用 API；接口或认证机制变化可能导致取数失败。没有系统托盘功能承诺。现有仓库未提供自动化测试项目或 CI 工作流；历史设计中的 HTML 抓取、.NET 8 和两秒轮询是早期方案，不代表当前实现。

代码入口及历史记录见 [项目记忆](docs/memory.md)、[变更记录](docs/changelog.md)。本次通过和未执行的检查均记录在 [收尾记录](docs/closeout.md)。
