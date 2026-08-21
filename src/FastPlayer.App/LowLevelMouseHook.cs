using System.Runtime.InteropServices;

namespace FastPlayer.App;

public sealed class LowLevelMouseHook : IDisposable
{
    private const int WhMouseLl = 14;
    private const int WmRButtonUp = 0x0205;

    private readonly IntPtr _targetHwnd;
    private readonly Action<int, int> _onRightClick;
    private HookProcDelegate? _proc;
    private IntPtr _hookId;

    public LowLevelMouseHook(IntPtr targetHwnd, Action<int, int> onRightClick)
    {
        _targetHwnd = targetHwnd;
        _onRightClick = onRightClick;
        _proc = HookCallback;
        var module = GetModuleHandle(null);
        _hookId = SetWindowsHookEx(WhMouseLl, _proc, module, 0);
    }

    public bool IsActive => _hookId != IntPtr.Zero;

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)WmRButtonUp)
        {
            var info = Marshal.PtrToStructure<MsLlHookStruct>(lParam);
            if (GetForegroundWindow() == _targetHwnd)
                _onRightClick(info.PtX, info.PtY);
        }
        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hookId != IntPtr.Zero)
        {
            _ = UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
        _proc = null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MsLlHookStruct
    {
        public int PtX;
        public int PtY;
        public int MouseData;
        public int Flags;
        public int Time;
        public IntPtr DwExtraInfo;
    }

    private delegate IntPtr HookProcDelegate(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProcDelegate lpfn, IntPtr hMod, int dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
}