using System.Runtime.InteropServices;

namespace FastPlayer.App;

public sealed class LowLevelMouseHook : IDisposable
{
    private const int WhMouseLl = 14;
    private const int WmRButtonUp = 0x0205;
    private const int WmMouseWheel = 0x020A;

    private readonly IntPtr _targetHwnd;
    private readonly Action<int, int>? _onRightClick;
    private readonly Action<int>? _onWheel;
    private HookProcDelegate? _proc;
    private IntPtr _hookId;

    public LowLevelMouseHook(IntPtr targetHwnd, Action<int, int>? onRightClick = null, Action<int>? onWheel = null)
    {
        _targetHwnd = targetHwnd;
        _onRightClick = onRightClick;
        _onWheel = onWheel;
        _proc = HookCallback;
        var module = GetModuleHandle(null);
        _hookId = SetWindowsHookEx(WhMouseLl, _proc, module, 0);
    }

    public bool IsActive => _hookId != IntPtr.Zero;

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            if (GetForegroundWindow() != _targetHwnd)
                return CallNextHookEx(_hookId, nCode, wParam, lParam);

            var info = Marshal.PtrToStructure<MsLlHookStruct>(lParam);
            if (wParam == (IntPtr)WmRButtonUp)
            {
                _onRightClick?.Invoke(info.PtX, info.PtY);
            }
            else if (wParam == (IntPtr)WmMouseWheel)
            {
                var delta = (short)(info.MouseData >> 16);
                if (delta != 0)
                    _onWheel?.Invoke(delta);
            }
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