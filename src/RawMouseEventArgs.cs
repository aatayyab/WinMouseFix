using System;

public sealed class RawMouseEventArgs : EventArgs
{
    public IntPtr DeviceHandle { get; }
    public string DeviceName { get; }
    public int X { get; }
    public int Y { get; }
    public bool IsAbsoluteMove { get; }

    public RawMouseEventArgs(IntPtr deviceHandle, string deviceName, int x, int y, bool isAbsoluteMove)
    {
        DeviceHandle = deviceHandle;
        DeviceName = deviceName;
        X = x;
        Y = y;
        IsAbsoluteMove = isAbsoluteMove;
    }
}
