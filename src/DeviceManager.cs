using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

public static class DeviceManager
{
    private const uint RIM_TYPEMOUSE = 0;
    private const uint RIDI_DEVICENAME = 0x20000007;

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICELIST
    {
        public IntPtr hDevice;
        public uint dwType;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRawInputDeviceList(
        IntPtr pRawInputDeviceList,
        ref uint puiNumDevices,
        uint cbSize);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern uint GetRawInputDeviceInfo(
        IntPtr hDevice,
        uint uiCommand,
        IntPtr pData,
        ref uint pcbSize);

    public static List<MouseDeviceInfo> GetMouseDevices()
    {
        var result = new List<MouseDeviceInfo>();
        uint deviceCount = 0;
        uint structSize = (uint)Marshal.SizeOf<RAWINPUTDEVICELIST>();

        uint countResult = GetRawInputDeviceList(IntPtr.Zero, ref deviceCount, structSize);
        if (countResult == uint.MaxValue || deviceCount == 0)
            return result;

        IntPtr buffer = Marshal.AllocHGlobal((int)(structSize * deviceCount));
        try
        {
            uint actualCount = deviceCount;
            countResult = GetRawInputDeviceList(buffer, ref actualCount, structSize);
            if (countResult == uint.MaxValue)
                return result;

            for (int i = 0; i < actualCount; i++)
            {
                IntPtr itemPtr = IntPtr.Add(buffer, i * (int)structSize);
                var item = Marshal.PtrToStructure<RAWINPUTDEVICELIST>(itemPtr);
                if (item.dwType != RIM_TYPEMOUSE)
                    continue;

                string name = GetDeviceName(item.hDevice);
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                string? vidPid = ExtractVidPid(name);
                bool touchpad = LooksLikeTouchpad(name);

                result.Add(new MouseDeviceInfo
                {
                    Handle = item.hDevice,
                    DeviceName = name,
                    VidPid = vidPid,
                    IsLikelyTouchpad = touchpad,
                    DisplayName = BuildDisplayName(name, vidPid, touchpad)
                });
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        return result;
    }

    public static string? ExtractVidPid(string deviceName)
    {
        if (string.IsNullOrWhiteSpace(deviceName))
            return null;

        Match match = Regex.Match(
            deviceName,
            @"VID_([0-9A-Fa-f]{4})&PID_([0-9A-Fa-f]{4})",
            RegexOptions.IgnoreCase);

        if (match.Success)
            return $"VID_{match.Groups[1].Value.ToUpperInvariant()}&PID_{match.Groups[2].Value.ToUpperInvariant()}";

        return null;
    }

    public static bool LooksLikeTouchpad(string deviceName)
    {
        string u = deviceName.ToUpperInvariant();
        return u.Contains("SYN") ||
               u.Contains("SYNAPTICS") ||
               u.Contains("ELAN") ||
               u.Contains("I2C") ||
               u.Contains("ACPI");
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

    private static string BuildDisplayName(string name, string? vidPid, bool touchpad)
    {
        string type = touchpad ? "Possible touchpad / internal device" : "Mouse / HID pointing device";
        string id = vidPid ?? "No USB VID/PID shown";

        // Keep the raw device path visible because that is the safest way to
        // distinguish two identical HID devices.
        return $"{id} — {type}\r\n{name}";
    }
}
