# 项目记忆

## 用量统计基线

- API 返回的是账户累计用量，不是单次请求消耗。会话与每日用量必须以首次采样值为基线计算差值。
- 不要用 `StartUsed == 0` 判断基线是否存在；套餐累计值合法地可能为 0，应根据是否已有采样记录判断。
- `UsageRecord.Timestamp` 当前使用本地时间；每日文件按本地日期分组。缓存可能跨过午夜，持久化时必须逐日期分组。

## 项目构建

- 项目当前实际目标框架是 `net10.0-windows`，构建脚本和产物路径说明必须与其保持一致。
- Debug 与 Release 构建均应保持 0 警告、0 错误。

## WebView2 认证

- WebView2 用户数据存放在 `%LOCALAPPDATA%/TokenMonitor/WebView2`，后台取数控件和登录窗口必须使用同一个 `CoreWebView2Environment`。
- 主数据源是在 WebView2 页面上下文中以 `credentials: include` 请求用量接口，不读取外部浏览器 Cookie 数据库。
- 手动 Cookie 只作为 WebView2 失败后的兜底，不应成为默认认证路径。
- 不要从控制台页面上下文跨域 `fetch` 用量接口；未登录时页面可能重定向到其他域名并得到状态 0。
- 不要把用量 API 当作 WebView 页面直接导航，部分运行环境会导致浏览器进程崩溃。应使用 WebView2 `CookieManager` 取得应用自身登录会话，再由 `HttpClient` 请求 API。
- WebView2 初始化任务失败后必须清除缓存任务，允许后续轮询重试瞬时 COM 初始化错误。
- CookieManager 调用必须设置超时，避免 WebView2 浏览器进程异常时阻塞整个轮询周期。
- 不要把后台 WebView2 控件放进 `AllowsTransparency=True` 的主悬浮窗；导航时浏览器进程可能崩溃。使用独立、非透明、屏幕外的后台宿主窗口。

## 悬浮窗布局

- 主窗口默认采用单行条形布局，目标是可放置于 Windows 标题栏区域；常驻界面优先减少遮挡，而非展示全部统计项。
- 当前默认宽度为 515、高度为 30 个 WPF 逻辑像素。高 DPI 环境会放大实际像素尺寸，新增字段时应优先压缩或放入展开详情。
- 今日与会话统计默认收起；设置使用独立窗口，不能为了临时操作改变主悬浮条尺寸。

## 2026-10-07 收尾状态

- 暂时暂停新增开发；恢复入口见 README、docs/plan.md 和 docs/closeout.md。
- 配置实际位于程序目录的 mimo_runtime/settings.json；该目录必须可写。旧 AppData 说明不适用于当前实现。
- 根目录没有解决方案，构建和发布必须指定 src/TokenMonitor/TokenMonitor.csproj；脚本通过自身目录定位项目。
- .agents 目录为空；未发现自动测试项目或 CI 工作流，历史人工验收不替代本次验证。
