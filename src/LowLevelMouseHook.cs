using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

public sealed class LowLevelMouseEventArgs : EventArgs
{
    public int Message { get; }
    public NativeMethods.POINT Point { get; }
    public bool IsInjected { get; }
    public bool Handled { get; set; }

    public LowLevelMouseEventArgs(int message, NativeMethods.POINT point, bool isInjected)
    {
        Message = message;
        Point = point;
        IsInjected = isInjected;
        Handled = false;
    }
}

public sealed class LowLevelMouseHook : IDisposable
{
    public event EventHandler<LowLevelMouseEventArgs>? MouseEvent;

    private const int WH_MOUSE_LL = 14;
    private const int WM_MOUSEMOVE = 0x0200;
    private const uint LLMHF_INJECTED = 0x00000001;

    private readonly LowLevelMouseProc _proc;
    private IntPtr _hookId = IntPtr.Zero;

    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public NativeMethods.POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int idHook,
        LowLevelMouseProc lpfn,
        IntPtr hMod,
        uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(
        IntPtr hhk,
        int nCode,
        IntPtr wParam,
        IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    public LowLevelMouseHook()
    {
        _proc = HookCallback;
        _hookId = SetHook(_proc);
        if (_hookId == IntPtr.Zero)
            throw new InvalidOperationException("SetWindowsHookEx(WH_MOUSE_LL) failed.");
    }

    private static IntPtr SetHook(LowLevelMouseProc proc)
    {
        using Process curProcess = Process.GetCurrentProcess();
        using ProcessModule? curModule = curProcess.MainModule;
        return SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(curModule?.ModuleName), 0);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
            bool injected = (info.flags & LLMHF_INJECTED) == LLMHF_INJECTED;
            var args = new LowLevelMouseEventArgs(wParam.ToInt32(), info.pt, injected);
            MouseEvent?.Invoke(this, args);

            if (args.Handled)
                return (IntPtr)1;
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
    }

    public static int MouseMoveMessage => WM_MOUSEMOVE;
}
