using System.Windows.Input;
using FastPlayer.Core.Player;

namespace FastPlayer.App.Controls;

public sealed class KeyboardShortcuts
{
    private readonly MpvPlayerService _service;

    public event EventHandler? FullscreenRequested;
    public event EventHandler? PlaylistToggleRequested;
    public event EventHandler? OpenFileRequested;
    public event EventHandler? SubtitleCycleRequested;
    public event EventHandler? AudioCycleRequested;
    public event EventHandler? SubtitleFileRequested;
    public event EventHandler? ScreenshotRequested;
    public event EventHandler? InfoRequested;
    public event EventHandler? TrackPanelToggleRequested;
    public event EventHandler? SettingsRequested;

    public KeyboardShortcuts(MpvPlayerService service)
    {
        _service = service;
    }

    public void Handle(Key key, bool ctrl, bool shift)
    {
        if (ctrl && key == Key.O)
        {
            OpenFileRequested?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (ctrl && key == Key.L)
        {
            PlaylistToggleRequested?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (ctrl && key == Key.T)
        {
            TrackPanelToggleRequested?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (shift && key == Key.S)
        {
            SubtitleFileRequested?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (ctrl && key == Key.OemComma)
        {
            SettingsRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        switch (key)
        {
            case Key.Space:
            case Key.K:
                _service.TogglePause();
                break;
            case Key.Left:
                _service.SeekRelative(-5);
                break;
            case Key.Right:
                _service.SeekRelative(5);
                break;
            case Key.Up:
                _service.SeekRelative(-30);
                break;
            case Key.Down:
                _service.SeekRelative(30);
                break;
            case Key.PageUp:
                _service.SeekRelative(-600);
                break;
            case Key.PageDown:
                _service.SeekRelative(600);
                break;
            case Key.F:
                FullscreenRequested?.Invoke(this, EventArgs.Empty);
                break;
            case Key.M:
                _service.ToggleMute();
                break;
            case Key.OemPlus:
            case Key.Add:
                _service.SetVolume(_service.Volume + 5);
                break;
            case Key.OemMinus:
            case Key.Subtract:
                _service.SetVolume(_service.Volume - 5);
                break;
            case Key.L:
                _service.CycleSpeed();
                break;
            case Key.N:
                _service.PlaylistNext();
                break;
            case Key.P:
                if (shift)
                    _service.PlaylistPrev();
                break;
            case Key.J:
                SubtitleCycleRequested?.Invoke(this, EventArgs.Empty);
                break;
            case Key.OemOpenBrackets:
                _service.SetSubtitleScale(_service.SubtitleScale - 0.2);
                break;
            case Key.OemCloseBrackets:
                _service.SetSubtitleScale(_service.SubtitleScale + 0.2);
                break;
            case Key.Oem3:
            case Key.D8:
                if (shift)
                    AudioCycleRequested?.Invoke(this, EventArgs.Empty);
                break;
            case Key.I:
                InfoRequested?.Invoke(this, EventArgs.Empty);
                break;
            case Key.S:
                if (!shift && !ctrl)
                    ScreenshotRequested?.Invoke(this, EventArgs.Empty);
                break;
        }
    }
}
