using System.Windows.Input;

namespace FastPlayer.App.Shortcuts;

public sealed class ShortcutBinding
{
    public ShortcutAction Action { get; set; }
    public Key Key { get; set; }
    public bool Ctrl { get; set; }
    public bool Shift { get; set; }
    public bool Alt { get; set; }

    public string Display =>
        (Alt ? "Alt+" : "") + (Ctrl ? "Ctrl+" : "") + (Shift ? "Shift+" : "") + KeyToString(Key);

    public override string ToString() => $"{Action}: {Display}";

    private static string KeyToString(Key key)
    {
        return key switch
        {
            Key.OemPlus or Key.Add => "+",
            Key.OemMinus or Key.Subtract => "-",
            Key.OemOpenBrackets => "[",
            Key.OemCloseBrackets => "]",
            Key.Oem3 => "#",
            Key.OemComma => ",",
            Key.Space => "Space",
            Key.PageUp => "PageUp",
            Key.PageDown => "PageDown",
            Key.Left => "←",
            Key.Right => "→",
            Key.Up => "↑",
            Key.Down => "↓",
            _ => key.ToString()
        };
    }
}