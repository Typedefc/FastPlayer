using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Media;

namespace FastPlayer.App.Controls;

public sealed class PlayerHost : ContentControl
{
    private const int GwlExStyle = -20;
    private const int WsExNoActivate = 0x08000000;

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

    public void ApplyMpvWindowHooks()
    {
        var child = FindMpvChildWindow();
        if (child != IntPtr.Zero)
            SetNoActivate(child);
    }

    private IntPtr FindMpvChildWindow()
    {
        var found = IntPtr.Zero;
        _ = EnumChildWindows(Hwnd, (child, _) =>
        {
            found = child;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    private void SetNoActivate(IntPtr hwnd)
    {
        var exStyle = GetWindowLongPtr(hwnd, GwlExStyle);
        if ((exStyle & new nint(WsExNoActivate)) == IntPtr.Zero)
            _ = SetWindowLongPtr(hwnd, GwlExStyle, exStyle | new nint(WsExNoActivate));
    }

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
}
