using System.Windows.Threading;
using FastPlayer.App.Controls;
using FastPlayer.Core.Player;

namespace FastPlayer.App.Player;

public sealed class PlaybackController
{
    private const ulong TimePosUserData = 1;
    private const ulong DurationUserData = 2;
    private readonly MpvPlayerService _service;
    private readonly PlayerControls _controls;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _timer;

    public PlaybackController(MpvPlayerService service, PlayerControls controls, Dispatcher dispatcher)
    {
        _service = service;
        _controls = controls;
        _dispatcher = dispatcher;
        service.ObserveProperty("time-pos", MpvFormat.Double, TimePosUserData);
        service.ObserveProperty("duration", MpvFormat.Double, DurationUserData);
        service.PropertyChange += OnPropertyChange;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
    }

    public void Refresh()
    {
        var duration = _service.DurationSeconds;
        var position = _service.PositionSeconds;
        if (double.IsNaN(duration) || duration <= 0)
            duration = _controls.LastDuration;
        if (double.IsNaN(position))
            position = 0;
        _controls.SetTime(position, duration);
    }

    private void OnPropertyChange(object? sender, MpvPropertyChangeEventArgs e)
    {
        if (e.ReplyUserData != DurationUserData)
            return;
        var duration = _service.DurationSeconds;
        if (double.IsNaN(duration) || duration <= 0)
            return;
        _dispatcher.BeginInvoke(() => _controls.SetDuration(duration));
    }
}
