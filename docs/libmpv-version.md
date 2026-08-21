# libmpv 版本记录

| 项 | 值 |
| --- | --- |
| 构建日期 | 2026-08-09 |
| git commit | dd5d17d328 |
| 源文件 | mpv-dev-x86_64-20260809-git-dd5d17d328.7z (shinchiro 构建) |
| 来源 | https://sourceforge.net/projects/mpv-player-windows/files/libmpv/ |
| 原始 DLL 名 | libmpv-2.dll (API v2.5) |
| 项目内文件名 | lib/mpv-1.dll（复制时改名） |
| 说明 | API v2.5 已实测；调用方式为自研 P/Invoke 封装（FastPlayer.Core/Player/MpvNative.cs），见下方偏差记录 |

## P1-0 兼容性验证结论与偏差记录（2026-08-19）

1. **Mpv.NET (1.2.0) 不兼容，已弃用**：该包面向 API v1（缺 `mpv_detach_destroy`，v2 已移除）。改为自研 P/Invoke 封装 `MpvNative.cs`（LoadLibraryW + GetProcAddress + 委托），GUI 层不直接 P/Invoke。
2. **命令调用统一用 `mpv_command_string`**：`mpv_command`（参数数组）经委托封送不可靠（实测 seek 行为异常），字符串命令实测正确。
3. **命令字符串路径须用正斜杠**：mpv 命令解析器把 `\D`、`\p` 等当转义序列，Windows 反斜杠路径会报 "Broken string escapes" / invalid parameter；`MpvPlayerService.Quote` 已统一替换为 `/`。
4. **属性移除**：`cache`、`watch-later` 属性在 0.41+ 已移除，不再设置；用 `save-position-on-quit=yes` 替代 watch-later。
5. **事件结构体实测确认**：`mpv_event`（24B）/ `mpv_event_log_message`（prefix/level/text/log_level）/ `mpv_event_property` 与 client.h 一致；log_level 为 4 字节枚举非指针。
6. **销毁顺序**：必须先停事件线程（Join）再 `mpv_terminate_destroy`，否则事件线程读已释放的 cur_event 内存导致退出崩溃。
7. **日志**：`mpv_request_log_messages("warn")` 正常；log 事件文本可安全 PtrToStringUTF8。
8. **字符串参数必须 UTF-8 封送（2026-08-19）**：所有委托的 string 参数须加 `[MarshalAs(UnmanagedType.LPUTF8Str)]`，否则按系统 ANSI（中文 Windows 为 GBK）封送，mpv 按 UTF-8 解析 → 中文路径乱码报 "Cannot open file ... Invalid argument"。实测发现于用户中文路径影片。
9. **默认 `ao=wasapi`（2026-08-19）**：本构建默认尝试 openal 且无 openal-soft.dll 时直接失败；显式设 wasapi。无音频端点机器（实测 WASAPI 报 "There are no playback devices available"）会无声音但视频正常，属环境限制。
10. **默认 `correct-pts=no`（2026-08-19）**：无 PTS 的 RTSP 直播流（实测 Giec 摄像头 "No video PTS! Making something up" + "Invalid video timestamp: 0.000000 -> 0.000000"，首帧后画面冻结）在默认 PTS 修正逻辑下逐帧被丢；设 correct-pts=no 后帧正常流动（vfps=20），VOD 无回归（SmokeTest 全绿）。
11. **实测坑（2026-08-19）**：libmpv 事件线程初始化完成后，播放中用 `mpv_command "set vo xxx"` 会报 "Video output default not found!" —— vo 只能在初始化前设置；本封装不设置 vo，用默认（gpu/d3d11）。`video-frame-count` 等 stats 属性在本构建中不可查询（property unavailable），呈现验证需用 time-pos/video-pts。
12. **弃用 `video-sync=display-resample`（2026-08-21）**：《开发文档》§5.4 推荐 display-resample，但实测在嵌入式（--wid）窗口模式下 mpv 检测到的显示刷新率错误（约 26Hz），导致 60fps 视频被重采样慢播约 2.3 倍（4K 60fps 样本 played 3.0s in 7s wall；软） ；改回默认 `video-sync=audio` 后实时（7.0s in 7s）。故删除该默认值，音频主时钟 + 默认 video-sync。30fps 及普通内容无回归（SmokeTest/MatrixTest 全绿）。