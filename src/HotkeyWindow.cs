using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public sealed class HotkeyWindow : NativeWindow, IDisposable
{
    public event EventHandler? ToggleRequested;
    public event EventHandler? ExitRequested;

    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_TOGGLE = 1;
    private const int HOTKEY_EXIT = 2;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public HotkeyWindow()
    {
        CreateHandle(new CreateParams());
        RegisterHotKey(Handle, HOTKEY_TOGGLE, MOD_CONTROL | MOD_ALT, (uint)Keys.M);
        RegisterHotKey(Handle, HOTKEY_EXIT, MOD_CONTROL | MOD_ALT, (uint)Keys.End);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            if (id == HOTKEY_TOGGLE)
                ToggleRequested?.Invoke(this, EventArgs.Empty);
            else if (id == HOTKEY_EXIT)
                ExitRequested?.Invoke(this, EventArgs.Empty);
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        UnregisterHotKey(Handle, HOTKEY_TOGGLE);
        UnregisterHotKey(Handle, HOTKEY_EXIT);
        DestroyHandle();
    }
}
