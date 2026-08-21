namespace FastPlayer.App.Shortcuts;

public enum ShortcutAction
{
    PlayPause,
    Stop,
    SeekBackward5,
    SeekForward5,
    SeekBackward30,
    SeekForward30,
    SeekBackward600,
    SeekForward600,
    VolumeUp,
    VolumeDown,
    Mute,
    Fullscreen,
    CycleSpeed,
    NextPlaylist,
    PrevPlaylist,
    CycleSubtitle,
    LoadSubtitle,
    SubtitleSmaller,
    SubtitleLarger,
    CycleAudio,
    Screenshot,
    ShowInfo,
    OpenFile,
    TogglePlaylist,
    ToggleTrackPanel,
    Settings,
}

public static class ShortcutActionNames
{
    public static string Display(ShortcutAction action)
    {
        return action switch
        {
            ShortcutAction.PlayPause => "播放/暂停",
            ShortcutAction.Stop => "停止",
            ShortcutAction.SeekBackward5 => "后退 5 秒",
            ShortcutAction.SeekForward5 => "前进 5 秒",
            ShortcutAction.SeekBackward30 => "后退 30 秒",
            ShortcutAction.SeekForward30 => "前进 30 秒",
            ShortcutAction.SeekBackward600 => "后退 10 分钟",
            ShortcutAction.SeekForward600 => "前进 10 分钟",
            ShortcutAction.VolumeUp => "音量 +",
            ShortcutAction.VolumeDown => "音量 -",
            ShortcutAction.Mute => "静音",
            ShortcutAction.Fullscreen => "全屏",
            ShortcutAction.CycleSpeed => "循环倍速",
            ShortcutAction.NextPlaylist => "下一集",
            ShortcutAction.PrevPlaylist => "上一集",
            ShortcutAction.CycleSubtitle => "切换字幕轨道",
            ShortcutAction.LoadSubtitle => "加载字幕文件",
            ShortcutAction.SubtitleSmaller => "字幕变小",
            ShortcutAction.SubtitleLarger => "字幕变大",
            ShortcutAction.CycleAudio => "切换音频轨道",
            ShortcutAction.Screenshot => "截图",
            ShortcutAction.ShowInfo => "播放信息",
            ShortcutAction.OpenFile => "打开文件",
            ShortcutAction.TogglePlaylist => "播放列表",
            ShortcutAction.ToggleTrackPanel => "字幕/音轨面板",
            ShortcutAction.Settings => "设置",
            _ => action.ToString()
        };
    }
}