using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Media;

namespace FastPlayer.App.Controls;

public sealed class PlayerHost : ContentControl
{
    private const int GwlExStyle = -20;
    private const int GwlWndProc = -4;
    private const int WsExNoActivate = 0x08000000;
    private const int WmKeyDown = 0x0100;
    private const int WmSysKeyDown = 0x0104;
    private const int WmChar = 0x0102;
    private const int VkProcessKey = 0xE5;
    private const int MapVkVscToVkEx = 3;

    private readonly WindowsFormsHost _host = new();
    private readonly System.Windows.Forms.Panel _panel = new()
    {
        Dock = System.Windows.Forms.DockStyle.Fill,
        BackColor = System.Drawing.Color.Black
    };

    private static WndProcDelegate? _mpvWndProc;
    private IntPtr _mpvHwnd;
    private IntPtr _oldMpvWndProc;

    public event EventHandler<System.Windows.Input.Key>? KeyPressed;

    public PlayerHost()
    {
        Focusable = false;
        Background = System.Windows.Media.Brushes.Black;
        _host.Child = _panel;
        Content = _host;
    }

    public IntPtr Hwnd => _panel.Handle;

    public bool HooksApplied => _mpvWndProc != null && _mpvHwnd != IntPtr.Zero;

    public void ApplyMpvWindowHooks()
    {
        var child = FindMpvChildWindow();
        if (child != IntPtr.Zero && _mpvWndProc == null)
        {
            _mpvHwnd = child;
            SetNoActivate(_mpvHwnd);
            HookKeyboard(_mpvHwnd);
        }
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

    private void HookKeyboard(IntPtr hwnd)
    {
        var oldProc = GetWindowLongPtr(hwnd, GwlWndProc);
        if (oldProc == IntPtr.Zero || _mpvWndProc != null)
            return;
        _oldMpvWndProc = oldProc;
        _mpvWndProc = (h, msg, wParam, lParam) =>
        {
            if (msg == WmKeyDown || msg == WmSysKeyDown)
            {
                var vk = ResolveVirtualKey(wParam, lParam);
                var key = System.Windows.Input.KeyInterop.KeyFromVirtualKey(vk);
                if (key != System.Windows.Input.Key.None)
                    KeyPressed?.Invoke(this, key);
                return IntPtr.Zero;
            }
            return CallWindowProc(_oldMpvWndProc, h, msg, wParam, lParam);
        };
        _ = SetWindowLongPtr(hwnd, GwlWndProc, Marshal.GetFunctionPointerForDelegate(_mpvWndProc));
    }

    private static int ResolveVirtualKey(IntPtr wParam, IntPtr lParam)
    {
        var vk = wParam.ToInt32();
        if (vk == VkProcessKey)
        {
            var scancode = (int)((lParam.ToInt64() >> 16) & 0xFF);
            if (scancode != 0)
            {
                var mapped = MapVirtualKey(scancode, MapVkVscToVkEx);
                if (mapped != 0)
                    vk = mapped;
            }
        }
        return vk;
    }

    private delegate IntPtr WndProcDelegate(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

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

    [DllImport("user32.dll")]
    private static extern IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int MapVirtualKey(int uCode, int uMapType);

    private static nint GetWindowLongPtr(IntPtr hWnd, int nIndex)
    {
        return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : new nint(GetWindowLong32(hWnd, nIndex));
    }

    private static nint SetWindowLongPtr(IntPtr hWnd, int nIndex, nint dwNewLong)
    {
        return IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : new nint(SetWindowLong32(hWnd, nIndex, (int)dwNewLong));
    }
}
