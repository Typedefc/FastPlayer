# FastPlayer

轻量、快速的 Windows 视频播放器。基于 **WPF（.NET 8）+ libmpv 内核**，启动快、硬解流畅，兼容常见视频格式。

下载即用：查看 [Releases](https://github.com/Typedefc/FastPlayer/releases) 获取安装包或便携版。

## 特性

- **快**：冷启动约 0.5s；mpv/libmpv 高性能内核 + 前后端分离渲染
- **全格式**：mpv/FFmpeg 解码，覆盖 MP4 / MKV / AVI / MOV / WMV / FLV / TS / WebM 等容器与 H.264 / HEVC / AV1 / VP9 等编码
- **硬解**：D3D11 硬件加速，失败自动回退软解（可手动强制软解）
- **视频渲染**：基于 mpv_render_context，视频直接进 WPF 画布，控制条/工具栏/OSD 可自由叠加（无 Airspace 遮挡）
- **字幕**：SRT / ASS（特效）/ 内嵌字幕，可加载外挂、切换轨道、调节字号与位置
- **播放控制**：进度条/音量/静音/倍速（0.5×~2.0× 音调不变）/全屏/截图/上一集下一集/自动连播
- **播放列表**：拖入文件或文件夹自动成列表、拖拽排序、m3u8 导入导出、边栏可收起
- **快捷键**：全部快捷键可视化自定义，支持冲突检测与一键重置
- **断点续播与会话恢复**：异常/正常退出后，重启可恢复进度、播放列表、音量等状态
- **界面**：深色主题、自定义标题栏、视频右键菜单、OSD 反馈、设置多标签页
- **单实例**：重复启动转入已有窗口并加载新文件

## 安装 / 使用

两种方式任选：

1. **安装包** `FastPlayerSetup.exe`：用户级安装（无需管理员），自动注册 .mp4/.mkv/.avi/.flv/.ts/.webm 等文件关联，右键"用 FastPlayer 打开"。
2. **便携版** `FastPlayerPortable.zip`：解压后直接运行 `FastPlayer.App.exe`。

启动后：拖入视频/文件夹即可播放，或顶部工具栏/右键菜单打开文件。

### 快捷键速查

完整表格见 [docs/键盘快捷键速查表.md](docs/键盘快捷键速查表.md)。常用：

| 按键 | 功能 |
| --- | --- |
| 空格 / K | 播放/暂停 |
| ← → / ↑ ↓ / PgUp PgDn | 后退/前进 5s / 30s / 10min |
| M / + - / 滚轮 | 静音 / 音量 |
| F | 全屏 |
| J / Shift+S / [ ] | 切换字幕 / 加载字幕 / 字幕字号 |
| L | 循环倍速 |
| N / Shift+P | 下一集 / 上一集 |
| S / I | 截图 / 播放信息 |
| Ctrl+O / Ctrl+L / Ctrl+T / Ctrl+, | 打开文件 / 播放列表 / 轨道面板 / 设置 |

## 开发

### 环境

- .NET SDK 8.0（x64）
- libmpv：见 [docs/libmpv-version.md](docs/libmpv-version.md)（版本、来源、API v2 偏差记录）

### 构建

```bash
dotnet build            # Debug
dotnet build -c Release # 发布
```

### 项目结构

```
src/FastPlayer.Core/    播放内核封装（P/Invoke libmpv、事件桥接、设置/会话持久化、播放列表 m3u8）
src/FastPlayer.App/     WPF UI（自定义标题栏、控制条、工具栏、OSD、右键菜单、播放列表、设置、快捷键）
tests/SmokeTest        冒烟测试
tests/MatrixTest       全格式矩阵回归
tests/ResumeTest       断点续播验证
tests/PerfTest         性能测试
build/                 Inno Setup 打包脚本（setup.iss）与发布输出
docs/                  文档（技术选型、开发计划、libmpv 记录、快捷键速查）
```

### 播放内核说明

- 自研 libmpv API v2 P/Invoke 封装（`MpvNative.cs` + `MpvPlayerService.cs`）
- 渲染用 `mpv_render_context`（软件后端），视频帧回传 WPF `WriteableBitmap` 显示（详见 [docs/libmpv-version.md](docs/libmpv-version.md) 偏差记录）
- 运行时依赖 `lib/mpv-1.dll`（约 115MB，随发布物单独携带，不入代码仓库）

## 许可证

Mpv（libmpv）为 GPL-2.0（LGPL 可选构建）。本项目通过官方 C API 链接 libmpv 独立使用，界面代码可保持闭源；若需商业发布，请另行咨询授权边界（如 H.264/HEVC 专利池授权）。