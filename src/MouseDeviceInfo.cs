using System;

public sealed class MouseDeviceInfo
{
    public IntPtr Handle { get; set; }
    public string DeviceName { get; set; } = "";
    public string? VidPid { get; set; }
    public bool IsLikelyTouchpad { get; set; }
    public string DisplayName { get; set; } = "";

    public override string ToString() => DisplayName;
}
