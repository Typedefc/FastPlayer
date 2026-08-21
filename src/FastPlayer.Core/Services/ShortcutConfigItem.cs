namespace FastPlayer.Core.Services;

public sealed class ShortcutConfigItem
{
    public string Action { get; set; } = "";
    public int Key { get; set; }
    public bool Ctrl { get; set; }
    public bool Shift { get; set; }
    public bool Alt { get; set; }
}