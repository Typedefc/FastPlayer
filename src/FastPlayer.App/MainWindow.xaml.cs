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
using FastPlayer.Core.Player;
using FastPlayer.Core.Services;

namespace FastPlayer.App;

public partial class MainWindow : Window
{
    private const double ControlBarRevealZone = 50;
    private const ulong PlaylistPosUserData = 10;
    private const ulong PauseUserData = 11;
    private MpvPlayerService? _service;
    private PlayerEvents? _events;
    private PlaybackController? _playback;
    private KeyboardShortcuts? _shortcuts;
    private string? _pendingPath;
    private readonly DispatcherTimer _hideTimer;
    private DispatcherTimer? _hoverTimer;
    private readonly SettingsService _settings;
    private readonly AppSettings _appSettings;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc callback, IntPtr lParam);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern nint GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern nint SetWindowLongPtr64(IntPtr hWnd, int nIndex, nint dwNewLong);

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    private static nint GetWindowLongPtr(IntPtr hWnd, int nIndex)
    {
        return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : new nint(GetWindowLong32(hWnd, nIndex));
    }

    private static nint SetWindowLongPtr(IntPtr hWnd, int nIndex, nint dwNewLong)
    {
        return IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : new nint(SetWindowLong32(hWnd, nIndex, (int)dwNewLong));
    }

    public MainWindow()
    {
        InitializeComponent();
        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FastPlayer");
        _settings = new SettingsService(dataDir);
        _appSettings = _settings.Load();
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
        Controls.SpeedClicked += (_, _) =>
        {
            if (_service != null)
            {
                _service.CycleSpeed();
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
        PlaylistPanel.FileSelected += (_, path) => OpenFile(path);
        PlaylistPanel.FolderRequested += (_, _) => ChooseFolder();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, InitPlayer);
        _hoverTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _hoverTimer.Tick += (_, _) => UpdateControlBarVisibility();
        _hoverTimer.Start();
    }

    private void MakeMpvWindowNonActivating()
    {
        const int GwlExStyle = -20;
        const int WsExNoActivate = 0x08000000;
        _ = EnumChildWindows(PlayerHost.Hwnd, (child, _) =>
        {
            var exStyle = GetWindowLongPtr(child, GwlExStyle);
            if ((exStyle & WsExNoActivate) == 0)
                _ = SetWindowLongPtr(child, GwlExStyle, exStyle | WsExNoActivate);
            return true;
        }, IntPtr.Zero);
    }

    private void UpdateControlBarVisibility()
    {
        if (_service == null)
            return;
        GetCursorPos(out var screenPt);
        var pos = PointFromScreen(new System.Windows.Point(screenPt.X, screenPt.Y));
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

    private void InitPlayer()
    {
        try
        {
            var libPath = Path.Combine(AppContext.BaseDirectory, "lib", "mpv-1.dll");
            _service = new MpvPlayerService(libPath);
            _service.FileLoaded += (_, _) => Dispatcher.BeginInvoke(() =>
            {
                TxtHint.Visibility = Visibility.Collapsed;
                Controls.SetPlaying(!_service.IsPaused);
                Controls.SetVolume(_service.Volume);
                Controls.SetMuted(_service.IsMuted);
                Controls.SetSpeed(_service.Speed);
            });
            _events = new PlayerEvents(_service);
            _events.EndFile += (_, _) => Dispatcher.BeginInvoke(() =>
            {
                TxtHint.Visibility = Visibility.Visible;
                Controls.SetPlaying(false);
            });
            _events.LogMessage += (_, m) => Debug.WriteLine($"[mpv] {m}");
        _service.Embed(PlayerHost.Hwnd);
        MakeMpvWindowNonActivating();
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, MakeMpvWindowNonActivating);
        Activate();
        Keyboard.Focus(this);
            _service.SetVolume(_appSettings.Volume);
            _service.SetSpeed(_appSettings.Speed);
            Controls.SetVolume(_appSettings.Volume);
            Controls.SetSpeed(_appSettings.Speed);
            _service.ObserveProperty("playlist-pos", MpvFormat.Int64, PlaylistPosUserData);
            _service.ObserveProperty("pause", MpvFormat.String, PauseUserData);
            _service.PropertyChange += (_, e) => Dispatcher.BeginInvoke(() =>
            {
                switch (e.ReplyUserData)
                {
                    case PlaylistPosUserData:
                        PlaylistPanel.SetCurrent(_service.PlaylistPosition);
                        break;
                    case PauseUserData:
                        Controls.SetPlaying(!_service.IsPaused);
                        break;
                }
            });
            _shortcuts = new KeyboardShortcuts(_service);
            _shortcuts.FullscreenRequested += (_, _) => Dispatcher.BeginInvoke(ToggleFullscreen);
            _shortcuts.PlaylistToggleRequested += (_, _) => Dispatcher.BeginInvoke(TogglePlaylist);
            _shortcuts.OpenFileRequested += (_, _) => Dispatcher.BeginInvoke(ChooseFile);
            _playback = new PlaybackController(_service, Controls, Dispatcher);
            _playback.Refresh();
            if (_pendingPath != null)
            {
                OpenFile(_pendingPath);
                _pendingPath = null;
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this, ex.Message, "FastPlayer", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    private void ToggleFullscreen()
    {
        if (WindowState == WindowState.Normal)
        {
            WindowState = WindowState.Maximized;
            WindowStyle = WindowStyle.None;
        }
        else
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = WindowState.Normal;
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
            _service.PlaylistClear();
            PlaylistPanel.Items.Clear();
            foreach (var item in items)
            {
                PlaylistPanel.Items.Add(item);
                _service.PlaylistAdd(item.Path);
            }
            PlaylistPanel.SetCurrent(0);
            _service.PlaylistPlayIndex(0);
            PlaylistPanel.Visibility = Visibility.Visible;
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
        PlaylistPanel.Visibility = PlaylistPanel.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;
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

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (_shortcuts == null)
            return;
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        _shortcuts.Handle(e.Key, ctrl, shift);
        e.Handled = true;
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        if (_service != null)
        {
            _appSettings.Volume = _service.Volume;
            _appSettings.Speed = _service.Speed;
        }
        _appSettings.WindowWidth = Width;
        _appSettings.WindowHeight = Height;
        if (WindowState != WindowState.Maximized)
        {
            _appSettings.WindowLeft = Left;
            _appSettings.WindowTop = Top;
        }
        _settings.Save(_appSettings);
        _service?.Dispose();
        _service = null;
    }
}
