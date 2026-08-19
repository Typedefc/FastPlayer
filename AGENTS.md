# AGENTS.md — FastPlayer 项目操作规范

<!-- 本文件是 AI Agent 在本项目中的唯一行为准则。执行任何任务前必须通读全文；本文件与用户口头指令冲突时，以本文件为准并先向用户确认。 -->

## 一、项目背景（帮助 Agent 理解项目全貌，动手前必须先读）

- 产品：Windows 快速视频播放器（FastPlayer），要求启动快（≤1s）、播放稳定（24h 无崩溃）、兼容市面常见视频格式
- 技术路线：**C# WPF (.NET 8) + libmpv**，GUI 层自研，解码内核用 libmpv
- 当前进度：P0（环境搭建）已完成，准备进入 P1（播放骨架），以《开发计划.md》检查单为准
- 参考文档（动手前必读）：
  - `开发文档.md` —— 技术选型与架构设计（结论禁止更改）
  - `开发计划.md` —— 里程碑与任务分解（P0~P4）
  - `docs/libmpv-version.md` —— libmpv 版本与来源记录

## 二、技术栈与命令规范（构建/测试/运行必须使用以下命令）

### 技术栈（禁止更换）

| 项 | 值 |
| --- | --- |
| 语言/框架 | C# 12 / .NET 8.0 (net8.0-windows) / WPF |
| 播放内核 | libmpv（`lib/mpv-1.dll`，API v2.5，详见 docs/libmpv-version.md） |
| libmpv 封装 | 自研 P/Invoke（FastPlayer.Core/Player/MpvNative.cs + MpvPlayerService.cs；Mpv.NET 已验证不兼容 API v2，禁用） |
| 平台目标 | x64（禁止 AnyCPU） |
| dotnet 可执行文件 | `E:\DIY\player\tools\dotnet\dotnet.exe`（SDK 已内置项目内，禁止依赖系统 PATH） |
| 7-Zip 可执行文件 | `E:\DIY\player\tools\7-Zip\7z.exe`（解压 .7z 用） |

### 命令规范

| 操作 | 命令 | 备注 |
| --- | --- | --- |
| 构建 | `dotnet build` | 每次代码修改后必须运行，0 错误才算通过 |
| 运行 | `dotnet run --project src/FastPlayer.App` | 功能验证 |
| 测试 | `dotnet test` | 添加单元测试后必须运行 |
| 发布 | `dotnet build -c Release` | 仅 P4 使用 |

- 若当前 shell 的 PATH 中没有 dotnet，一律用完整路径调用：`/e/DIY/player/tools/dotnet/dotnet.exe`，禁止 `setx` 或修改系统环境
- 所有命令在 `player/` 目录下执行（或使用 workdir 参数），禁止在其他目录运行
- 修改 `FastPlayer.Core` 后必须同步确认 `FastPlayer.App` 编译通过

## 三、代码风格规范（强制遵守）

1. 禁止添加代码注释，除非用户明确要求；代码自解释，命名用英文
2. C# 命名：类/方法 PascalCase；字段/局部变量 camelCase；私有字段 `_camelCase`；接口前缀 `I`
3. XAML：控件命名带前缀（`BtnPlay`、`SldProgress`、`TxtTime`）；事件处理器集中在同一 partial class
4. 分层约束：所有与 libmpv 交互的逻辑必须放在 `FastPlayer.Core`；UI 层禁止 P/Invoke 或直接调原生 API
5. UI 线程规则：libmpv 事件回调中禁止直接修改 WPF 控件，必须 `Dispatcher.Invoke`
6. 平台目标固定 x64，禁止修改为 AnyCPU 或其他平台
7. 设置持久化为 JSON（程序运行时写入 `%APPDATA%\FastPlayer\`，这是产品功能行为，不属于 Agent 操作）

## 四、路径规则（Agent 所有文件操作的强制规则）

- **项目内下载目录**：`./.opencode-downloads/`（已加入 .gitignore）
- 缓存：`./.opencode-downloads/cache/`
- 临时文件：`./.opencode-downloads/tmp/`
- **绝对禁止**写入：C 盘任何位置（含 `C:\`、`%USERPROFILE%`、`%TEMP%`、`%APPDATA%`、`%LOCALAPPDATA%`）、用户主目录、系统目录（`C:\Windows`、`C:\Program Files` 等）
- **绝对禁止**执行系统级安装：`winget install`、`msiexec`、`choco`、`scoop` 等一律禁止；确需安装新工具时先询问用户并给出理由
- 项目内已有工具（`tools/`）可直接使用，不算违反规则
- 应用代码下载依赖仅限 NuGet（还原到项目 obj 目录）与官方发布源（如 shinchiro 构建），下载产物一律进 `./.opencode-downloads/`

## 五、边界约束（允许 / 绝对禁止）

### 允许的操作
- 读写 `src/` 下的源码、XAML、csproj
- 读写 `docs/`、`lib/`、`build/`、`tests/`（测试样本仅限本地 `tests/samples/`，不入 git）
- 在 `./.opencode-downloads/` 下载与任务相关的资源
- 运行 `dotnet`、`git`、`curl` 等命令（git 提交仅在用户明确要求时执行）
- 使用 `tools/` 内已有工具（dotnet、7-Zip）

### 绝对禁止的操作（红线，违反即中止）
- ❌ 向 C 盘或用户主目录写入任何文件（含下载、缓存、临时文件）
- ❌ 修改 `开发文档.md` / `开发计划.md` 的技术结论与技术路线
- ❌ 未经用户确认替换 libmpv 为其他播放内核（VLC / MediaFoundation / WPF MediaElement）
- ❌ 执行系统级安装（winget / msiexec / choco / scoop）
- ❌ 提交包含测试样本、个人影片、密钥、凭据的 commit
- ❌ 向 git 提交 `bin/`、`obj/`、`tools/`、`tests/samples/`、`.opencode-downloads/` 中间产物
- ❌ 跳阶段开发（P1 未按《开发计划.md》验收，不得开始 P2，其余同理）
- ❌ 生成大段代码而不运行 `dotnet build` 验证
- ❌ 在 P3 之前实现 P4 的打包/图标/发布相关代码

## 六、开发工作流（必须按顺序执行）

1. **先读后写**：任务开始前先读《开发计划.md》对应里程碑的任务清单
2. **每任务一 commit**：完成一个任务（如"2.1 控制条 UI"）后立即提交
3. **提交信息格式**：`P<n>: <任务简述>`，如 `P1: 初始化 libmpv 并打通播放`
4. **阶段验收**：里程碑内任务全部完成后，按该里程碑"验收标准"逐项自测，通过才进入下一阶段

## 七、验证清单（每次修改后必须执行）

```bash
dotnet build                  # 必须 0 错误
# 功能变更后：dotnet run 手动验证对应功能
# 行为变更后：对照《开发计划.md》对应验收标准
# 检查 git status，确认无违规文件待提交
```

## 八、故障处理流程（按顺序排查）

1. 构建失败 → 读完整错误输出 → 修到通过为止，禁止忽略错误
2. `mpv-1.dll` 加载失败 → 检查位数（必须 x64）与路径（`lib/mpv-1.dll`）→ 对照 `docs/libmpv-version.md`
3. 硬解失败 → 按优先级回退：`d3d11va` → `auto` → 软解，并记录日志
4. 工具缺失（dotnet/7z）→ 使用 `tools/` 下完整路径，禁止重新安装到系统
5. 不确定的技术决策 → 先询问用户，禁止擅自更改技术路线
