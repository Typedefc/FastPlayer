using System.Windows.Input;

namespace FastPlayer.App.Shortcuts;

public sealed class ShortcutManager
{
    public event EventHandler<ShortcutAction>? ActionInvoked;

    private readonly List<ShortcutBinding> _bindings;

    public ShortcutManager(IEnumerable<ShortcutBinding>? customBindings = null)
    {
        _bindings = customBindings != null
            ? customBindings.ToList()
            : GetDefaultBindings();
    }

    public IReadOnlyList<ShortcutBinding> Bindings => _bindings;

    public static List<ShortcutBinding> GetDefaultBindings()
    {
        return new List<ShortcutBinding>
        {
            New(ShortcutAction.PlayPause, Key.Space),
            New(ShortcutAction.PlayPause, Key.K),
            New(ShortcutAction.Stop, Key.OemPipe),
            New(ShortcutAction.SeekBackward5, Key.Left),
            New(ShortcutAction.SeekForward5, Key.Right),
            New(ShortcutAction.SeekBackward30, Key.Up),
            New(ShortcutAction.SeekForward30, Key.Down),
            New(ShortcutAction.SeekBackward600, Key.PageUp),
            New(ShortcutAction.SeekForward600, Key.PageDown),
            New(ShortcutAction.VolumeUp, Key.OemPlus),
            New(ShortcutAction.VolumeDown, Key.OemMinus),
            New(ShortcutAction.Mute, Key.M),
            New(ShortcutAction.Fullscreen, Key.F),
            New(ShortcutAction.CycleSpeed, Key.L),
            New(ShortcutAction.NextPlaylist, Key.N),
            New(ShortcutAction.PrevPlaylist, Key.P, shift: true),
            New(ShortcutAction.CycleSubtitle, Key.J),
            New(ShortcutAction.LoadSubtitle, Key.S, shift: true),
            New(ShortcutAction.SubtitleSmaller, Key.OemOpenBrackets),
            New(ShortcutAction.SubtitleLarger, Key.OemCloseBrackets),
            New(ShortcutAction.CycleAudio, Key.Oem3, shift: true),
            New(ShortcutAction.Screenshot, Key.S),
            New(ShortcutAction.ShowInfo, Key.I),
            New(ShortcutAction.OpenFile, Key.O, ctrl: true),
            New(ShortcutAction.TogglePlaylist, Key.L, ctrl: true),
            New(ShortcutAction.ToggleTrackPanel, Key.T, ctrl: true),
            New(ShortcutAction.Settings, Key.OemComma, ctrl: true),
        };
    }

    private static ShortcutBinding New(ShortcutAction action, Key key, bool ctrl = false, bool shift = false, bool alt = false)
    {
        return new ShortcutBinding { Action = action, Key = key, Ctrl = ctrl, Shift = shift, Alt = alt };
    }

    public void Execute(Key key, bool ctrl, bool shift, bool alt)
    {
        var action = FindAction(key, ctrl, shift, alt);
        if (action.HasValue)
            ActionInvoked?.Invoke(this, action.Value);
    }

    public ShortcutAction? FindAction(Key key, bool ctrl, bool shift, bool alt)
    {
        foreach (var b in _bindings)
        {
            if (b.Key == key && b.Ctrl == ctrl && b.Shift == shift && b.Alt == alt)
                return b.Action;
        }
        return null;
    }

    public ShortcutBinding? FindConflict(ShortcutAction action, Key key, bool ctrl, bool shift, bool alt)
    {
        foreach (var b in _bindings)
        {
            if (b.Action != action && b.Key == key && b.Ctrl == ctrl && b.Shift == shift && b.Alt == alt)
                return b;
        }
        return null;
    }

    public bool SetBinding(ShortcutAction action, Key key, bool ctrl, bool shift, bool alt, out ShortcutAction? conflict)
    {
        conflict = FindConflict(action, key, ctrl, shift, alt)?.Action;
        if (conflict.HasValue)
            return false;

        var existing = _bindings.Where(b => b.Action == action).ToList();
        foreach (var b in existing)
            _bindings.Remove(b);

        _bindings.Add(new ShortcutBinding { Action = action, Key = key, Ctrl = ctrl, Shift = shift, Alt = alt });
        return true;
    }

    public IReadOnlyList<ShortcutBinding> GetBindings(ShortcutAction action)
    {
        return _bindings.Where(b => b.Action == action).ToList();
    }

    public void ResetAll()
    {
        _bindings.Clear();
        _bindings.AddRange(GetDefaultBindings());
    }

    public void ReplaceBindings(IEnumerable<ShortcutBinding> bindings)
    {
        _bindings.Clear();
        _bindings.AddRange(bindings);
    }
}