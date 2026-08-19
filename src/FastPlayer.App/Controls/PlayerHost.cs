using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Media;

namespace FastPlayer.App.Controls;

public sealed class PlayerHost : ContentControl
{
    private readonly WindowsFormsHost _host = new();
    private readonly System.Windows.Forms.Panel _panel = new()
    {
        Dock = System.Windows.Forms.DockStyle.Fill,
        BackColor = System.Drawing.Color.Black
    };

    public PlayerHost()
    {
        Focusable = false;
        Background = System.Windows.Media.Brushes.Black;
        _host.Child = _panel;
        Content = _host;
    }

    public IntPtr Hwnd => _panel.Handle;
}