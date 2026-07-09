using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public sealed class RawInputListener : NativeWindow, IDisposable
{
    public event EventHandler<RawMouseEventArgs>? RawMouseInput;

    private readonly Dictionary<IntPtr, string> _deviceNameCache = new();

    private const int WM_INPUT = 0x00FF;
    private const uint RID_INPUT = 0x10000003;
    private const uint RIDI_DEVICENAME = 0x20000007;
    private const uint RIM_TYPEMOUSE = 0;
    private const int RIDEV_INPUTSINK = 0x00000100;
    private const ushort MOUSE_MOVE_ABSOLUTE = 0x0001;

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICE
    {
        public ushort usUsagePage;
        public ushort usUsage;
        public int dwFlags;
        public IntPtr hwndTarget;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTHEADER
    {
        public uint dwType;
        public uint dwSize;
        public IntPtr hDevice;
        public IntPtr wParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWMOUSE
    {
        public ushort usFlags;
        public uint ulButtons;
        public ushort usButtonFlags;
        public ushort usButtonData;
        public int lLastX;
        public int lLastY;
        public uint ulExtraInformation;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUT
    {
        public RAWINPUTHEADER header;
        public RAWMOUSE mouse;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(
        RAWINPUTDEVICE[] pRawInputDevices,
        uint uiNumDevices,
        uint cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRawInputData(
        IntPtr hRawInput,
        uint uiCommand,
        IntPtr pData,
        ref uint pcbSize,
        uint cbSizeHeader);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern uint GetRawInputDeviceInfo(
        IntPtr hDevice,
        uint uiCommand,
        IntPtr pData,
        ref uint pcbSize);

    public RawInputListener()
    {
        CreateHandle(new CreateParams());

        var rid = new RAWINPUTDEVICE[1];
        rid[0].usUsagePage = 0x01; // Generic desktop controls
        rid[0].usUsage = 0x02;     // Mouse
        rid[0].dwFlags = RIDEV_INPUTSINK;
        rid[0].hwndTarget = Handle;

        if (!RegisterRawInputDevices(rid, (uint)rid.Length, (uint)Marshal.SizeOf<RAWINPUTDEVICE>()))
            throw new InvalidOperationException("RegisterRawInputDevices failed.");
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_INPUT)
            ProcessRawInput(m.LParam);

        base.WndProc(ref m);
    }

    private void ProcessRawInput(IntPtr hRawInput)
    {
        uint size = 0;
        GetRawInputData(hRawInput, RID_INPUT, IntPtr.Zero, ref size, (uint)Marshal.SizeOf<RAWINPUTHEADER>());
        if (size == 0)
            return;

        IntPtr buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            uint readSize = size;
            uint result = GetRawInputData(hRawInput, RID_INPUT, buffer, ref readSize, (uint)Marshal.SizeOf<RAWINPUTHEADER>());
            if (result != size)
                return;

            var raw = Marshal.PtrToStructure<RAWINPUT>(buffer);
            if (raw.header.dwType != RIM_TYPEMOUSE)
                return;

            int x = raw.mouse.lLastX;
            int y = raw.mouse.lLastY;
            if (x == 0 && y == 0)
                return;

            bool absolute = (raw.mouse.usFlags & MOUSE_MOVE_ABSOLUTE) == MOUSE_MOVE_ABSOLUTE;
            string deviceName = GetCachedDeviceName(raw.header.hDevice);

            RawMouseInput?.Invoke(this, new RawMouseEventArgs(raw.header.hDevice, deviceName, x, y, absolute));
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private string GetCachedDeviceName(IntPtr hDevice)
    {
        if (_deviceNameCache.TryGetValue(hDevice, out string? cached))
            return cached;

        string name = GetDeviceName(hDevice);
        _deviceNameCache[hDevice] = name;
        return name;
    }

    private static string GetDeviceName(IntPtr hDevice)
    {
        uint size = 0;
        GetRawInputDeviceInfo(hDevice, RIDI_DEVICENAME, IntPtr.Zero, ref size);
        if (size == 0)
            return "";

        IntPtr namePtr = Marshal.AllocHGlobal((int)size * 2);
        try
        {
            uint readSize = size;
            uint result = GetRawInputDeviceInfo(hDevice, RIDI_DEVICENAME, namePtr, ref readSize);
            if (result == uint.MaxValue)
                return "";

            return Marshal.PtrToStringUni(namePtr) ?? "";
        }
        finally
        {
            Marshal.FreeHGlobal(namePtr);
        }
    }

    public void Dispose()
    {
        DestroyHandle();
    }
}
