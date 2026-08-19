using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using FastPlayer.App.Player;
using FastPlayer.Core.Player;

namespace FastPlayer.App;

public partial class MainWindow : Window
{
    private const double ControlBarRevealZone = 50;
    private MpvPlayerService? _service;
    private PlayerEvents? _events;
    private PlaybackController? _playback;
    private string? _pendingPath;
    private readonly DispatcherTimer _hideTimer;

    public MainWindow()
    {
        InitializeComponent();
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
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, InitPlayer);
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
            _playback = new PlaybackController(_service, Controls);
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
            _service.LoadFile(path);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this, ex.Message, "FastPlayer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Window_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop) ? System.Windows.DragDropEffects.Copy : System.Windows.DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] files && files.Length > 0)
            OpenFile(files[0]);
        e.Handled = true;
    }

    private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_service == null)
            return;
        var pos = e.GetPosition(this);
        if (pos.Y >= ActualHeight - ControlBarRevealZone)
        {
            Controls.ShowControls();
            _hideTimer.Stop();
        }
        else if (Controls.IsVisibleNow && !Controls.IsMouseOver)
        {
            _hideTimer.Start();
        }
    }

    private void Window_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _hideTimer.Start();
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (_service == null)
            return;
        switch (e.Key)
        {
            case Key.Space:
                _service.TogglePause();
                Controls.SetPlaying(!_service.IsPaused);
                e.Handled = true;
                break;
            case Key.Left:
                _service.SeekRelative(-5);
                e.Handled = true;
                break;
            case Key.Right:
                _service.SeekRelative(5);
                e.Handled = true;
                break;
        }
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _service?.Dispose();
        _service = null;
    }
}
