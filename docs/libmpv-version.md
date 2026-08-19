# libmpv 版本记录

| 项 | 值 |
| --- | --- |
| 构建日期 | 2026-08-09 |
| git commit | dd5d17d328 |
| 源文件 | mpv-dev-x86_64-20260809-git-dd5d17d328.7z (shinchiro 构建) |
| 来源 | https://sourceforge.net/projects/mpv-player-windows/files/libmpv/ |
| 原始 DLL 名 | libmpv-2.dll (API v2.5) |
| 项目内文件名 | lib/mpv-1.dll（复制时改名以兼容 Mpv.NET 默认加载名） |
| 说明 | API v2 与 Mpv.NET(2021, API v1) 可能存在兼容问题，P1 阶段需实测；失败则改用 P/Invoke 直调 libmpv-2.dll |