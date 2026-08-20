using System.Runtime.InteropServices;

namespace FastPlayer.App;

public sealed class LowLevelKeyboardHook : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmSysKeyDown = 0x0104;
    private const int VkProcessKey = 0xE5;
    private const int MapVkVscToVkEx = 3;

    private readonly IntPtr _targetHwnd;
    private readonly Action<int> _onKey;
    private HookProcDelegate? _proc;
    private IntPtr _hookId;

    public LowLevelKeyboardHook(IntPtr targetHwnd, Action<int> onKey)
    {
        _targetHwnd = targetHwnd;
        _onKey = onKey;
        _proc = HookCallback;
        var curModule = GetModuleHandle(null);
        _hookId = SetWindowsHookEx(WhKeyboardLl, _proc, curModule, 0);
    }

    public bool IsActive => _hookId != IntPtr.Zero;

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var msg = wParam.ToInt32();
            if (msg == WmKeyDown || msg == WmSysKeyDown)
            {
                var info = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
                if (GetForegroundWindow() == _targetHwnd)
                {
                    var vk = ResolveVirtualKey(info.VkCode, info.ScanCode);
                    _onKey(vk);
                    return new IntPtr(1);
                }
            }
        }
        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private static int ResolveVirtualKey(int vk, int scancode)
    {
        if (vk == VkProcessKey && scancode != 0)
        {
            var mapped = MapVirtualKey(scancode, MapVkVscToVkEx);
            if (mapped != 0)
                vk = mapped;
        }
        return vk;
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
    private struct KbdLlHookStruct
    {
        public int VkCode;
        public int ScanCode;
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

    [DllImport("user32.dll")]
    private static extern int MapVirtualKey(int uCode, int uMapType);
}
