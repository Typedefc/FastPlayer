using System.Windows;
using System.Windows.Controls;

namespace FastPlayer.App.Controls;

public partial class PlayerControls : System.Windows.Controls.UserControl
{
    private bool _playing;
    private bool _muted;
    private bool _draggingProgress;
    private double _lastPosition;
    private double _lastDuration;
    private double _lastVolume = 100;
    private bool _suppressProgressEvents;

    public event EventHandler? PlayPauseClicked;
    public event EventHandler? StopClicked;
    public event EventHandler? MuteClicked;
    public event EventHandler<double>? SpeedSelected;
    public event EventHandler? FullscreenClicked;
    public event EventHandler<double>? SeekRequested;
    public event EventHandler<double>? VolumeChanged;

    public PlayerControls()
    {
        InitializeComponent();
        SldVolume.ValueChanged += SldVolume_ValueChanged;
        SldProgress.ValueChanged += SldProgress_ValueChanged;
        SldProgress.PreviewMouseLeftButtonDown += (_, _) =>
        {
            _draggingProgress = true;
            ShowProgressTip();
        };
        SldProgress.PreviewMouseLeftButtonUp += SldProgress_PreviewMouseLeftButtonUp;
        SldProgress.MouseMove += SldProgress_MouseMove;
        SldProgress.MouseLeave += (_, _) => ProgressTip.Visibility = Visibility.Collapsed;
    }

    private void SldProgress_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (SldProgress.ActualWidth <= 0)
            return;
        var pos = e.GetPosition(SldProgress);
        var ratio = Math.Clamp(pos.X / SldProgress.ActualWidth, 0, 1);
        var time = ratio * SldProgress.Maximum;
        TxtProgressTip.Text = Format(time);
        var tipX = pos.X - ProgressTip.ActualWidth / 2;
        ProgressTip.Margin = new Thickness(Math.Max(0, tipX), 2, 0, 0);
        if (_draggingProgress || !ProgressTip.IsVisible)
            ProgressTip.Visibility = Visibility.Visible;
    }

    private void ShowProgressTip()
    {
        ProgressTip.Visibility = Visibility.Visible;
    }

    public bool IsVisibleNow => Visibility == Visibility.Visible;

    public void ShowControls()
    {
        Visibility = Visibility.Visible;
    }

    public void HideControls()
    {
        Visibility = Visibility.Collapsed;
    }

    public void SetPlaying(bool playing)
    {
        _playing = playing;
        TxtPlayIcon.Text = playing ? "\uE769" : "\uE768";
    }

    public void SetTime(double position, double duration)
    {
        _lastPosition = position;
        TxtTime.Text = $"{Format(position)} / {Format(duration)}";
        if (!_draggingProgress)
        {
            _suppressProgressEvents = true;
            SldProgress.Maximum = duration > 0 ? duration : 1;
            SldProgress.Value = position;
            _suppressProgressEvents = false;
        }
    }

    public void SetVolume(double volume)
    {
        _lastVolume = volume;
        if (_muted)
            return;
        SldVolume.Value = volume;
    }

    public void SetMuted(bool muted, bool restoreVolume = false)
    {
        _muted = muted;
        TxtMuteIcon.Text = muted ? "\uE74F" : "\uE767";
        if (restoreVolume && !muted)
            SldVolume.Value = _lastVolume;
    }

    public void SetSpeed(double speed)
    {
        TxtSpeed.Text = $"{speed:0.0}x";
    }

    public void SetDuration(double duration)
    {
        SldProgress.Maximum = duration > 0 ? duration : 1;
        _lastDuration = duration;
    }

    private void Control_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _draggingProgress = false;
    }

    private void Control_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
    }

    private void BtnPlay_Click(object sender, RoutedEventArgs e)
    {
        PlayPauseClicked?.Invoke(this, EventArgs.Empty);
    }

    private void BtnStop_Click(object sender, RoutedEventArgs e)
    {
        StopClicked?.Invoke(this, EventArgs.Empty);
    }

    private void BtnMute_Click(object sender, RoutedEventArgs e)
    {
        MuteClicked?.Invoke(this, EventArgs.Empty);
    }

    private void BtnSpeed_Click(object sender, RoutedEventArgs e)
    {
        SpeedMenu.PlacementTarget = BtnSpeed;
        SpeedMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        SpeedMenu.IsOpen = true;
    }

    private void SpeedMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.MenuItem { Tag: string tag } && double.TryParse(tag, out var speed))
            SpeedSelected?.Invoke(this, speed);
    }

    private void BtnFullscreen_Click(object sender, RoutedEventArgs e)
    {
        FullscreenClicked?.Invoke(this, EventArgs.Empty);
    }

    private void SldVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_muted)
            VolumeChanged?.Invoke(this, e.NewValue);
    }

    private void SldProgress_PreviewMouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_draggingProgress)
        {
            _draggingProgress = false;
            SeekRequested?.Invoke(this, SldProgress.Value);
        }
    }

    private void SldProgress_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_suppressProgressEvents && !_draggingProgress)
            TxtTime.Text = $"{Format(e.NewValue)} / {Format(SldProgress.Maximum)}";
    }

    internal double LastPosition => _lastPosition;
    internal double LastDuration => _lastDuration;

    private static string Format(double seconds)
    {
        if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
            seconds = 0;
        var t = TimeSpan.FromSeconds(seconds);
        return t.TotalHours >= 1 ? t.ToString(@"hh\:mm\:ss") : t.ToString(@"mm\:ss");
    }
}
