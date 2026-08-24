using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using FastPlayer.App.Controls;
using FastPlayer.App.Models;
using FastPlayer.App.Player;
using FastPlayer.App.Shortcuts;
using FastPlayer.Core.Player;
using FastPlayer.Core.Services;

namespace FastPlayer.App;

public partial class MainWindow : Window
{
    private const double ControlBarRevealZone = 50;
    private const double ToolbarRevealZone = 76;
    private const ulong PauseUserData = 11;
    private const ulong MuteUserData = 12;
    private const ulong SpeedUserData = 13;
    private MpvPlayerService? _service;
    private PlayerEvents? _events;
    private PlaybackController? _playback;
    private ShortcutManager? _shortcuts;
    private LowLevelKeyboardHook? _keyboardHook;
    private LowLevelMouseHook? _mouseHook;
    private int _playlistIndex = -1;
    private string? _pendingPath;
    private readonly DispatcherTimer _hideTimer;
    private readonly DispatcherTimer _hideTopTimer;
    private DispatcherTimer? _hoverTimer;
    private readonly SettingsService _settings;
    private readonly AppSettings _appSettings;
    private SessionService? _session;
    private DispatcherTimer? _sessionTimer;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    public MainWindow()
    {
        InitializeComponent();
        try
        {
            Icon = new System.Windows.Media.Imaging.BitmapImage(
                new Uri(Path.Combine(AppContext.BaseDirectory, "Assets.ico")));
        }
        catch
        {
        }
        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FastPlayer");
        _settings = new SettingsService(dataDir);
        _appSettings = _settings.Load();
        _session = new SessionService(dataDir);
        RestoreWindowState();
        if (App.StartupFile is string file)
            _pendingPath = file;
        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            if (!IsMouseOver)
                Controls.HideControls();
        };
        _hideTopTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _hideTopTimer.Tick += (_, _) =>
        {
            _hideTopTimer.Stop();
            if (!TopToolbar.IsMouseOver)
                TopToolbar.Hide();
        };
        WireControls();
    }

    private void RestoreWindowState()
    {
        if (double.IsNaN(_appSettings.WindowLeft) || double.IsNaN(_appSettings.WindowTop))
            return;
        Width = _appSettings.WindowWidth;
        Height = _appSettings.WindowHeight;
        Left = _appSettings.WindowLeft;
        Top = _appSettings.WindowTop;
    }

    private void WireControls()
    {
        Controls.PlayPauseClicked += (_, _) =>
        {
            if (_service != null)
            {
                _service.TogglePause();
                Controls.SetPlaying(!_service.IsPaused);
            }
        };
        Controls.StopClicked += (_, _) =>
        {
            if (_service != null)
            {
                _service.Pause();
                _service.Seek(0);
                Controls.SetPlaying(false);
            }
        };
        Controls.MuteClicked += (_, _) =>
        {
            if (_service != null)
            {
                _service.ToggleMute();
                Controls.SetMuted(_service.IsMuted);
                Controls.SetVolume(_service.Volume);
            }
        };
        Controls.SpeedSelected += (_, speed) =>
        {
            if (_service != null)
            {
                _service.SetSpeed(speed);
                Controls.SetSpeed(_service.Speed);
            }
        };
        Controls.FullscreenClicked += (_, _) => ToggleFullscreen();
        Controls.SeekRequested += (_, seconds) => _service?.Seek(seconds);
        Controls.VolumeChanged += (_, volume) =>
        {
            if (_service != null)
            {
                _service.SetVolume(volume);
                if (volume > 0 && _service.IsMuted)
                {
                    _service.Unmute();
                    Controls.SetMuted(false);
                }
            }
        };
        PlaylistPanel.FileSelected += (_, path) =>
        {
            var idx = PlaylistPanel.Items.IndexOfPath(path);
            if (idx >= 0)
                _playlistIndex = idx;
            OpenFile(path);
        };
        PlaylistPanel.FolderRequested += (_, _) => ChooseFolder();
        PlaylistPanel.ItemRemoveRequested += (_, index) =>
        {
            if (index < 0 || index >= PlaylistPanel.Items.Count)
                return;
            PlaylistPanel.Items.RemoveAt(index);
            if (index < _playlistIndex)
                _playlistIndex--;
            else if (index == _playlistIndex)
                _playlistIndex = -1;
        };
        PlaylistPanel.ClearRequested += (_, _) =>
        {
            PlaylistPanel.Items.Clear();
            _playlistIndex = -1;
        };
        PlaylistPanel.ExportRequested += (_, _) => ExportPlaylist();
        PlaylistPanel.ImportRequested += (_, _) => ImportPlaylist();
        PlaylistPanel.PlaylistOrderChanged += (_, _) =>
        {
            if (_playlistIndex >= 0 && _playlistIndex < PlaylistPanel.Items.Count)
                _playlistIndex = PlaylistPanel.Items.IndexOfPath(_service?.CurrentFilePath ?? "");
        };
        TopToolbar.OpenFileRequested += (_, _) => ChooseFile();
        TopToolbar.OpenFolderRequested += (_, _) => ChooseFolder();
        TopToolbar.PlayPauseRequested += (_, _) =>
        {
            if (_service != null)
            {
                _service.TogglePause();
                Controls.SetPlaying(!_service.IsPaused);
                TopToolbar.SetPlaying(!_service.IsPaused);
            }
        };
        TopToolbar.StopRequested += (_, _) =>
        {
            if (_service != null)
            {
                _service.Pause();
                _service.Seek(0);
                Controls.SetPlaying(false);
                TopToolbar.SetPlaying(false);
            }
        };
        TopToolbar.PreviousRequested += (_, _) => PlayPrevInList();
        TopToolbar.NextRequested += (_, _) => PlayNextInList();
        TopToolbar.ScreenshotRequested += (_, _) => TakeScreenshot();
        TopToolbar.TrackToggleRequested += (_, _) => ToggleTrackPanel();
        TopToolbar.PlaylistToggleRequested += (_, _) => TogglePlaylist();
        TopToolbar.SettingsRequested += (_, _) => OpenSettings();
        TitleBar.MinimizeRequested += (_, _) => WindowState = WindowState.Minimized;
        TitleBar.MaximizeToggleRequested += (_, _) => ToggleMaximize();
        TitleBar.CloseRequested += (_, _) => Close();
        TrackPanel.SubtitleFileRequested += (_, path) => _service?.AddSubtitleFile(path);
        TrackPanel.CycleSubtitleRequested += (_, _) =>
        {
            if (_service != null)
            {
                _service.CycleSubtitle();
                UpdateTrackStatus();
            }
        };
        TrackPanel.CycleAudioRequested += (_, _) =>
        {
            if (_service != null)
            {
                _service.CycleAudio();
                UpdateTrackStatus();
            }
        };
        TrackPanel.SubtitleScaleChanged += (_, larger) =>
        {
            if (_service != null)
                _service.SetSubtitleScale(_service.SubtitleScale + (larger ? 0.2 : -0.2));
        };
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _hoverTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _hoverTimer.Tick += (_, _) => UpdateControlBarVisibility();
        _hoverTimer.Start();
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, InitPlayer);
    }
    private void UpdateControlBarVisibility()
    {
        if (_service == null)
            return;
        GetCursorPos(out var screenPt);
        var pos = PointFromScreen(new System.Windows.Point(screenPt.X, screenPt.Y));

        var inTopZone = pos.Y <= ToolbarRevealZone;
        if (inTopZone)
        {
            TopToolbar.Show();
            _hideTopTimer.Stop();
        }
        else if (TopToolbar.IsVisibleNow && !TopToolbar.IsMouseOver)
        {
            _hideTopTimer.Start();
        }

        var inBottomZone = pos.Y >= ActualHeight - ControlBarRevealZone;
        if (inBottomZone)
        {
            Controls.ShowControls();
            _hideTimer.Stop();
        }
        else if (Controls.IsVisibleNow && !Controls.IsMouseOver)
        {
            _hideTimer.Start();
        }
    }

    private async void InitPlayer()
    {
        try
        {
            var libPath = Path.Combine(AppContext.BaseDirectory, "lib", "mpv-1.dll");
            var service = await Task.Run(() => new MpvPlayerService(libPath, App.SafeMode, renderMode: true));
            _service = service;
            PlayerHost.Attach(_service);
            Activate();
            Keyboard.Focus(this);
            _service.FileLoaded += (_, _) => Dispatcher.BeginInvoke(() =>
            {
                TxtHint.Visibility = Visibility.Collapsed;
                Title = _service.MediaTitle;
                TitleBar.SetTitle(_service.MediaTitle);
                Controls.SetPlaying(!_service.IsPaused);
                TopToolbar.SetPlaying(!_service.IsPaused);
                Controls.SetVolume(_service.Volume);
                Controls.SetMuted(_service.IsMuted);
                Controls.SetSpeed(_service.Speed);
                UpdateTrackStatus();
                if (_sessionPendingPosition >= 0)
                {
                    var seek = _sessionPendingPosition;
                    _sessionPendingPosition = -1;
                    _ = DelaySeekAsync(seek);
                }
            });
            _events = new PlayerEvents(_service);
            _events.EndFile += (_, _) => Dispatcher.BeginInvoke(() =>
            {
                if (_playlistIndex >= 0 && _playlistIndex + 1 < PlaylistPanel.Items.Count)
                {
                    _playlistIndex++;
                    PlaylistPanel.SetCurrent(_playlistIndex);
                    _service.LoadFile(PlaylistPanel.Items[_playlistIndex].Path);
                    return;
                }
                TxtHint.Visibility = Visibility.Visible;
                Controls.SetPlaying(false);
            });
            _events.LogMessage += (_, m) =>
            {
                Debug.WriteLine($"[mpv] {m}");
                App.Logger?.Info("mpv: " + m);
                if (_service != null && _service.HardwareDecodingMode == "d3d11va" &&
                    (m.Contains("Failed to initialize", StringComparison.OrdinalIgnoreCase) ||
                     m.Contains("hardware decoder", StringComparison.OrdinalIgnoreCase) &&
                     m.Contains("error", StringComparison.OrdinalIgnoreCase)))
                {
                    _service.SetHardwareDecoding("auto");
                }
            };
            _service.SetVolume(_appSettings.Volume);
            _service.SetSpeed(_appSettings.Speed);
            _service.SetSubtitleScale(_appSettings.SubtitleScale);
            if (_appSettings.DisableHardwareDecoding)
                _service.SetHardwareDecoding("no");
            Controls.SetVolume(_appSettings.Volume);
            Controls.SetSpeed(_appSettings.Speed);
            _service.ObserveProperty("pause", MpvFormat.String, PauseUserData);
            _service.ObserveProperty("mute", MpvFormat.String, MuteUserData);
            _service.ObserveProperty("speed", MpvFormat.Double, SpeedUserData);
            _service.PropertyChange += (_, e) => Dispatcher.BeginInvoke(() =>
            {
                switch (e.ReplyUserData)
                {
                    case PauseUserData:
                        Controls.SetPlaying(!_service.IsPaused);
                        TopToolbar.SetPlaying(!_service.IsPaused);
                        break;
                    case MuteUserData:
                        Controls.SetMuted(_service.IsMuted);
                        break;
                    case SpeedUserData:
                        Controls.SetSpeed(_service.Speed);
                        break;
                }
            });
            _shortcuts = new ShortcutManager(LoadShortcutBindings());
            _shortcuts.ActionInvoked += (_, action) => Dispatcher.BeginInvoke(() =>
            {
                try
                {
                    ExecuteAction(action);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[shortcut] {ex.Message}");
                }
            });
            _keyboardHook = new LowLevelKeyboardHook(new WindowInteropHelper(this).Handle, vk =>
                Dispatcher.BeginInvoke(() =>
                {
                    try
                    {
                        var key = KeyInterop.KeyFromVirtualKey(vk);
                        var ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                        var shift = (GetAsyncKeyState(0x10) & 0x8000) != 0;
                        var alt = (GetAsyncKeyState(0x12) & 0x8000) != 0;
                        _shortcuts.Execute(key, ctrl, shift, alt);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[shortcut] {ex.Message}");
                    }
                }));
            _mouseHook = new LowLevelMouseHook(new WindowInteropHelper(this).Handle,
                onRightClick: (_, _) =>
                    Dispatcher.BeginInvoke(() =>
                    {
                        try
                        {
                            VideoContextMenu.PlacementTarget = RootGrid;
                            VideoContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
                            VideoContextMenu.IsOpen = true;
                        }
                        catch { }
                    }),
                onWheel: delta => Dispatcher.BeginInvoke(() =>
                {
                    if (_service != null)
                    {
                        if (_service.IsMuted)
                        {
                            _service.Unmute();
                            Controls.SetMuted(_service.IsMuted);
                        }
                        _service.SetVolume(_service.Volume + (delta > 0 ? 5 : -5));
                        Controls.SetVolume(_service.Volume);
                        _service.ShowOsd(VolumeBar());
                    }
                }));
            _playback = new PlaybackController(_service, Controls, Dispatcher);
            _playback.Refresh();
            _sessionTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            _sessionTimer.Tick += (_, _) => SaveSessionSnapshot();
            _sessionTimer.Start();
            if (_pendingPath != null)
            {
                OpenFile(_pendingPath);
                _pendingPath = null;
            }
            else
            {
                _ = Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, CheckSessionRestore);
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this, ex.Message, "FastPlayer", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    private bool _fullscreen;

    private void ToggleFullscreen()
    {
        _fullscreen = !_fullscreen;
        WindowStyle = WindowStyle.None;
        if (_fullscreen)
        {
            WindowState = WindowState.Maximized;
            TitleBar.Visibility = Visibility.Collapsed;
            TopToolbar.Hide();
            Controls.HideControls();
        }
        else
        {
            WindowState = WindowState.Normal;
            TitleBar.Visibility = Visibility.Visible;
            TitleBar.SetMaximized(false);
        }
    }

    private void ToggleMaximize()
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
            TitleBar.SetMaximized(false);
        }
        else
        {
            WindowState = WindowState.Maximized;
            TitleBar.SetMaximized(true);
        }
    }

    public void OpenFile(string path)
    {
        bool isUrl = path.Contains("://");
        if (!isUrl && !File.Exists(path))
        {
            System.Windows.MessageBox.Show(this, $"文件不存在：{path}", "FastPlayer", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_service == null)
        {
            _pendingPath = path;
            return;
        }
        try
        {
            if (!isUrl)
                _appSettings.LastDirectory = Path.GetDirectoryName(path);
            _service.LoadFile(path);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this, ex.Message, "FastPlayer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void OpenPaths(IEnumerable<string> paths)
    {
        var items = new Playlist();
        items.AddFiles(paths);
        if (items.Count == 0)
            return;

        if (_service == null)
        {
            _pendingPath = items[0].Path;
            return;
        }

        try
        {
            PlaylistPanel.Items.Clear();
            foreach (var item in items)
                PlaylistPanel.Items.Add(item);
            _playlistIndex = 0;
            PlaylistPanel.SetCurrent(0);
            PlaylistPanel.Visibility = Visibility.Visible;
            _service.LoadFile(items[0].Path);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this, ex.Message, "FastPlayer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ChooseFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "选择视频文件夹"
        };
        if (dialog.ShowDialog(this) == true)
            OpenPaths(new[] { dialog.FolderName });
    }

    private void ChooseFile()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "打开视频",
            Filter = "视频文件|*.mp4;*.mkv;*.avi;*.mov;*.wmv;*.flv;*.ts;*.m2ts;*.webm;*.mpg;*.mpeg;*.m4v|所有文件|*.*",
            Multiselect = true
        };
        if (dialog.ShowDialog(this) == true)
            OpenPaths(dialog.FileNames);
    }

    private void TogglePlaylist()
    {
        if (PlaylistPanel.Visibility == Visibility.Visible)
        {
            PlaylistPanel.Visibility = Visibility.Collapsed;
            return;
        }
        PlaylistPanel.Visibility = Visibility.Visible;
        TrackPanel.Visibility = Visibility.Collapsed;
    }

    private void ToggleTrackPanel()
    {
        if (TrackPanel.Visibility == Visibility.Visible)
        {
            TrackPanel.Visibility = Visibility.Collapsed;
            return;
        }
        TrackPanel.Visibility = Visibility.Visible;
        PlaylistPanel.Visibility = Visibility.Collapsed;
    }

    private void ExportPlaylist()
    {
        if (PlaylistPanel.Items.Count == 0)
            return;
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "导出播放列表",
            Filter = "播放列表 (*.m3u8)|*.m3u8",
            FileName = "播放列表.m3u8",
            DefaultExt = ".m3u8"
        };
        if (dialog.ShowDialog(this) == true)
        {
            PlaylistService.ExportM3u8(PlaylistPanel.GetPaths(), dialog.FileName);
            _service?.ShowOsd("播放列表已导出");
        }
    }

    private void ImportPlaylist()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "导入播放列表",
            Filter = "播放列表 (*.m3u8;*.m3u)|*.m3u8;*.m3u",
            Multiselect = false
        };
        if (dialog.ShowDialog(this) == true)
        {
            var paths = PlaylistService.ImportM3u8(dialog.FileName);
            if (paths.Count > 0)
                OpenPaths(paths);
        }
    }

    private void MenuOpenFile_Click(object sender, RoutedEventArgs e) => ChooseFile();

    private void MenuOpenFolder_Click(object sender, RoutedEventArgs e) => ChooseFolder();

    private void MenuPlayPause_Click(object sender, RoutedEventArgs e) => ExecuteAction(ShortcutAction.PlayPause);

    private void MenuStop_Click(object sender, RoutedEventArgs e) => ExecuteAction(ShortcutAction.Stop);

    private void MenuPrev_Click(object sender, RoutedEventArgs e) => PlayPrevInList();

    private void MenuNext_Click(object sender, RoutedEventArgs e) => PlayNextInList();

    private void MenuSpeed_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.MenuItem { Tag: string tag } && double.TryParse(tag, out var speed) && _service != null)
        {
            _service.SetSpeed(speed);
            Controls.SetSpeed(_service.Speed);
        }
    }

    private void MenuLoadSubtitle_Click(object sender, RoutedEventArgs e) => ChooseSubtitleFile();

    private void MenuCycleSubtitle_Click(object sender, RoutedEventArgs e) => ExecuteAction(ShortcutAction.CycleSubtitle);

    private void MenuSubtitleLarger_Click(object sender, RoutedEventArgs e) => ExecuteAction(ShortcutAction.SubtitleLarger);

    private void MenuSubtitleSmaller_Click(object sender, RoutedEventArgs e) => ExecuteAction(ShortcutAction.SubtitleSmaller);

    private void MenuCycleAudio_Click(object sender, RoutedEventArgs e) => ExecuteAction(ShortcutAction.CycleAudio);

    private void MenuScreenshot_Click(object sender, RoutedEventArgs e) => ExecuteAction(ShortcutAction.Screenshot);

    private void MenuFullscreen_Click(object sender, RoutedEventArgs e) => ExecuteAction(ShortcutAction.Fullscreen);

    private void MenuInfo_Click(object sender, RoutedEventArgs e) => ShowInfoPanel();

    private void MenuPlaylist_Click(object sender, RoutedEventArgs e) => TogglePlaylist();

    private void MenuTrackPanel_Click(object sender, RoutedEventArgs e) => ToggleTrackPanel();

    private void MenuSettings_Click(object sender, RoutedEventArgs e) => OpenSettings();

    private void OpenSettings()
    {
        var window = new SettingsWindow(_appSettings, _shortcuts!, _service?.ApiVersion ?? 0)
        {
            Owner = this
        };
        if (window.ShowDialog() == true)
        {
            _appSettings.Volume = window.Volume;
            _appSettings.Speed = window.Speed;
            _appSettings.SubtitleScale = window.SubtitleScale;
            _appSettings.DisableHardwareDecoding = window.DisableHardwareDecoding;
            if (_service != null)
            {
                _service.SetVolume(window.Volume);
                _service.SetSpeed(window.Speed);
                _service.SetSubtitleScale(window.SubtitleScale);
                _service.SetHardwareDecoding(window.DisableHardwareDecoding ? "no" : "d3d11va");
            }
        }
    }

    private void ChooseSubtitleFile()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "加载字幕",
            Filter = "字幕文件|*.srt;*.ass;*.ssa;*.sub;*.smi|所有文件|*.*"
        };
        if (dialog.ShowDialog(this) == true && _service != null)
        {
            _service.AddSubtitleFile(dialog.FileName);
            UpdateTrackStatus();
        }
    }

    private void TakeScreenshot()
    {
        if (_service == null)
            return;
        var picturesDir = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        var subDir = Path.Combine(picturesDir, "FastPlayer");
        Directory.CreateDirectory(subDir);
        _service.Screenshot(subDir);
    }

    private void UpdateTrackStatus()
    {
        if (_service == null)
            return;
        var subId = _service.CurrentSubtitleId;
        TrackPanel.SetSubtitleStatus(string.IsNullOrEmpty(subId) ? "无字幕" : $"字幕轨道: {subId}");
        var audioId = _service.CurrentAudioId;
        TrackPanel.SetAudioStatus(string.IsNullOrEmpty(audioId) ? "无音频" : $"音频轨道: {audioId}");
    }

    private void ShowInfoPanel()
    {
        if (_service == null)
            return;
        var info = $"解码: {_service.HardwareDecoderName}\n" +
                   $"视频: {_service.VideoFormat}\n" +
                   $"音频: {_service.AudioFormat}\n" +
                   $"速度: {_service.Speed:F1}x\n" +
                   $"音量: {(int)_service.Volume}%\n" +
                   $"位置: {_service.PositionSeconds:F1}s / {_service.DurationSeconds:F1}s";
        System.Windows.MessageBox.Show(this, info, "播放信息", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Window_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop) ? System.Windows.DragDropEffects.Copy : System.Windows.DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            if (files.Length == 1 && File.Exists(files[0]) && Playlist.IsVideoFile(files[0]))
                OpenFile(files[0]);
            else
                OpenPaths(files);
        }
        e.Handled = true;
    }

    private List<ShortcutBinding>? LoadShortcutBindings()
    {
        if (_appSettings.Shortcuts is not { Count: > 0 } items)
            return null;
        var list = new List<ShortcutBinding>();
        foreach (var item in items)
        {
            if (Enum.TryParse<ShortcutAction>(item.Action, out var action))
            {
                list.Add(new ShortcutBinding
                {
                    Action = action,
                    Key = (Key)item.Key,
                    Ctrl = item.Ctrl,
                    Shift = item.Shift,
                    Alt = item.Alt
                });
            }
        }
        return list.Count > 0 ? list : null;
    }

    private List<ShortcutConfigItem>? SaveShortcutBindings()
    {
        if (_shortcuts == null)
            return null;
        var items = new List<ShortcutConfigItem>();
        foreach (var b in _shortcuts.Bindings)
        {
            items.Add(new ShortcutConfigItem
            {
                Action = b.Action.ToString(),
                Key = (int)b.Key,
                Ctrl = b.Ctrl,
                Shift = b.Shift,
                Alt = b.Alt
            });
        }
        return items;
    }

    private static string FormatTime(double seconds)
    {
        if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
            seconds = 0;
        var t = TimeSpan.FromSeconds(seconds);
        return t.TotalHours >= 1 ? t.ToString(@"hh\:mm\:ss") : t.ToString(@"mm\:ss");
    }

    private string VolumeBar()
    {
        var volume = Math.Clamp(_service?.Volume ?? 0, 0, 100);
        var filled = (int)Math.Round(volume / 10.0);
        var bar = new string('█', filled) + new string('·', 10 - filled);
        return $"音量 {volume:0}%\n{bar}";
    }

    private void PlayNextInList()
    {
        if (_service == null || _playlistIndex < 0 || PlaylistPanel.Items.Count == 0)
            return;
        var next = (_playlistIndex + 1) % PlaylistPanel.Items.Count;
        _playlistIndex = next;
        PlaylistPanel.SetCurrent(next);
        _service.LoadFile(PlaylistPanel.Items[next].Path);
    }

    private void PlayPrevInList()
    {
        if (_service == null || _playlistIndex < 0 || PlaylistPanel.Items.Count == 0)
            return;
        var prev = (_playlistIndex - 1 + PlaylistPanel.Items.Count) % PlaylistPanel.Items.Count;
        _playlistIndex = prev;
        PlaylistPanel.SetCurrent(prev);
        _service.LoadFile(PlaylistPanel.Items[prev].Path);
    }

    private void ExecuteAction(ShortcutAction action)
    {
        if (_service == null)
            return;
        switch (action)
        {
            case ShortcutAction.PlayPause:
                _service.TogglePause();
                Controls.SetPlaying(!_service.IsPaused);
                TopToolbar.SetPlaying(!_service.IsPaused);
                break;
            case ShortcutAction.Stop:
                _service.Pause();
                _service.Seek(0);
                Controls.SetPlaying(false);
                TopToolbar.SetPlaying(false);
                break;
            case ShortcutAction.SeekBackward5:
                _service.SeekRelative(-5);
                _service.ShowOsd($"◀ {FormatTime(_service.PositionSeconds)}");
                break;
            case ShortcutAction.SeekForward5:
                _service.SeekRelative(5);
                _service.ShowOsd($"▶ {FormatTime(_service.PositionSeconds)}");
                break;
            case ShortcutAction.SeekBackward30:
                _service.SeekRelative(-30);
                _service.ShowOsd($"◀ {FormatTime(_service.PositionSeconds)}");
                break;
            case ShortcutAction.SeekForward30:
                _service.SeekRelative(30);
                _service.ShowOsd($"▶ {FormatTime(_service.PositionSeconds)}");
                break;
            case ShortcutAction.SeekBackward600:
                _service.SeekRelative(-600);
                _service.ShowOsd($"◀ {FormatTime(_service.PositionSeconds)}");
                break;
            case ShortcutAction.SeekForward600:
                _service.SeekRelative(600);
                _service.ShowOsd($"▶ {FormatTime(_service.PositionSeconds)}");
                break;
            case ShortcutAction.VolumeUp:
                _service.SetVolume(_service.Volume + 5);
                _service.ShowOsd(VolumeBar());
                break;
            case ShortcutAction.VolumeDown:
                _service.SetVolume(_service.Volume - 5);
                _service.ShowOsd(VolumeBar());
                break;
            case ShortcutAction.Mute:
                _service.ToggleMute();
                Controls.SetMuted(_service.IsMuted);
                _service.ShowOsd(_service.IsMuted ? "已静音" : "取消静音");
                break;
            case ShortcutAction.Fullscreen:
                ToggleFullscreen();
                break;
            case ShortcutAction.CycleSpeed:
                _service.CycleSpeed();
                _service.ShowOsd($"倍速 {_service.Speed:0.0}x");
                break;
            case ShortcutAction.NextPlaylist:
                PlayNextInList();
                break;
            case ShortcutAction.PrevPlaylist:
                PlayPrevInList();
                break;
            case ShortcutAction.CycleSubtitle:
                _service.CycleSubtitle();
                UpdateTrackStatus();
                _service.ShowOsd($"字幕 {_service.CurrentSubtitleId}");
                break;
            case ShortcutAction.LoadSubtitle:
                ChooseSubtitleFile();
                break;
            case ShortcutAction.SubtitleSmaller:
                _service.SetSubtitleScale(_service.SubtitleScale - 0.2);
                _service.ShowOsd($"字幕 {_service.SubtitleScale:0.0}x");
                break;
            case ShortcutAction.SubtitleLarger:
                _service.SetSubtitleScale(_service.SubtitleScale + 0.2);
                _service.ShowOsd($"字幕 {_service.SubtitleScale:0.0}x");
                break;
            case ShortcutAction.CycleAudio:
                _service.CycleAudio();
                UpdateTrackStatus();
                _service.ShowOsd($"音频 {_service.CurrentAudioId}");
                break;
            case ShortcutAction.Screenshot:
                TakeScreenshot();
                _service.ShowOsd("已截图");
                break;
            case ShortcutAction.ShowInfo:
                ShowInfoPanel();
                break;
            case ShortcutAction.OpenFile:
                ChooseFile();
                break;
            case ShortcutAction.TogglePlaylist:
                TogglePlaylist();
                break;
            case ShortcutAction.ToggleTrackPanel:
                ToggleTrackPanel();
                break;
            case ShortcutAction.Settings:
                OpenSettings();
                break;
        }
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (_keyboardHook == null || _shortcuts == null)
            return;
        e.Handled = true;
    }

    private double _sessionPendingPosition = -1;

    private async Task DelaySeekAsync(double seek)
    {
        if (_service == null || seek < 0)
            return;
        for (var i = 0; i < 50 && _service != null; i++)
        {
            var pos = _service.PositionSeconds;
            if (!double.IsNaN(pos) && pos > 0.1)
                break;
            await Task.Delay(100);
        }
        if (_service != null)
        {
            var duration = _service.DurationSeconds;
            var target = (!double.IsNaN(duration) && duration > 1 && seek > duration - 1)
                ? duration - 1
                : seek;
            _service.Seek(target);
        }
    }

    private void SaveSessionSnapshot()
    {
        if (_service == null || _session == null)
            return;
        var snapshot = new SessionSnapshot();
        foreach (var item in PlaylistPanel.Items)
            snapshot.Playlist.Add(item.Path);
        snapshot.CurrentIndex = _playlistIndex;
        snapshot.LastFile = _service.CurrentFilePath;
        snapshot.Position = _service.PositionSeconds;
        snapshot.Volume = _service.Volume;
        snapshot.Speed = _service.Speed;
        snapshot.SubtitleTrackId = _service.CurrentSubtitleId;
        snapshot.AudioTrackId = _service.CurrentAudioId;
        snapshot.WindowWidth = Width;
        snapshot.WindowHeight = Height;
        snapshot.WindowLeft = Left;
        snapshot.WindowTop = Top;
        _session.Save(snapshot);
    }

    private void CheckSessionRestore()
    {
        if (_session?.Load() is not SessionSnapshot snapshot || !snapshot.IsValid)
        {
            _session?.Clear();
            return;
        }
        var choice = System.Windows.MessageBox.Show(this,
            "检测到上次播放会话，是否恢复播放列表和进度？",
            "FastPlayer", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (choice == MessageBoxResult.Yes)
            RestoreSession(snapshot);
        else
            _session.Clear();
    }

    private void RestoreSession(SessionSnapshot snapshot)
    {
        if (_service == null)
            return;
        _sessionPendingPosition = snapshot.Position;

        if (snapshot.Playlist.Count > 0 && snapshot.CurrentIndex >= 0 && snapshot.CurrentIndex < snapshot.Playlist.Count)
        {
            PlaylistPanel.Items.Clear();
            foreach (var path in snapshot.Playlist)
                PlaylistPanel.Items.Add(new PlaylistItem(path));
            _playlistIndex = snapshot.CurrentIndex;
            PlaylistPanel.SetCurrent(snapshot.CurrentIndex);
            PlaylistPanel.Visibility = Visibility.Visible;
            _service.LoadFile(snapshot.Playlist[snapshot.CurrentIndex]);
        }
        else if (!string.IsNullOrEmpty(snapshot.LastFile))
        {
            _playlistIndex = -1;
            OpenFile(snapshot.LastFile);
        }

        _service.SetVolume(snapshot.Volume);
        _service.SetSpeed(snapshot.Speed);
        if (!string.IsNullOrEmpty(snapshot.SubtitleTrackId))
            _service.Set("sid", snapshot.SubtitleTrackId);
        if (!string.IsNullOrEmpty(snapshot.AudioTrackId))
            _service.Set("aid", snapshot.AudioTrackId);
        if (!double.IsNaN(snapshot.WindowLeft) && !double.IsNaN(snapshot.WindowTop))
        {
            Width = snapshot.WindowWidth;
            Height = snapshot.WindowHeight;
            Left = snapshot.WindowLeft;
            Top = snapshot.WindowTop;
        }
        Controls.SetVolume(snapshot.Volume);
        Controls.SetSpeed(snapshot.Speed);
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _keyboardHook?.Dispose();
        _keyboardHook = null;
        _mouseHook?.Dispose();
        _mouseHook = null;
        if (_service != null)
        {
            _appSettings.Volume = _service.Volume;
            _appSettings.Speed = _service.Speed;
            _appSettings.SubtitleScale = _service.SubtitleScale;
        }
        _appSettings.WindowWidth = Width;
        _appSettings.WindowHeight = Height;
        if (WindowState != WindowState.Maximized)
        {
            _appSettings.WindowLeft = Left;
            _appSettings.WindowTop = Top;
        }
        _appSettings.Shortcuts = SaveShortcutBindings();
        _settings.Save(_appSettings);
        _sessionTimer?.Stop();
        SaveSessionSnapshot();
        _service?.Dispose();
        _service = null;
    }
}
