using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

public sealed class MouseFixApplicationContext : ApplicationContext
{
    private readonly AppConfig _config;
    private readonly NotifyIcon _trayIcon;
    private readonly Icon _appIcon;
    private readonly ContextMenuStrip _menu = new();
    private readonly RawInputListener _rawInput;
    private readonly LowLevelMouseHook _mouseHook;
    private readonly HotkeyWindow _hotkeys;

    private readonly object _activityLock = new();
    private DateTime _lastSelectedDeviceUtc = DateTime.MinValue;
    private DateTime _lastOtherDeviceUtc = DateTime.MinValue;
    private string _lastRawDeviceName = "";

    private bool _haveLastPoint;
    private NativeMethods.POINT _lastHardwarePoint;

    private readonly object _controllerLock = new();
    private double _controllerX;
    private double _controllerY;

    private ToolStripMenuItem? _enabledItem;
    private ToolStripMenuItem? _invertXItem;
    private ToolStripMenuItem? _invertYItem;
    private ToolStripMenuItem? _smartModeItem;
    private ToolStripMenuItem? _strictModeItem;
    private ToolStripMenuItem? _startupItem;
    private ToolStripMenuItem? _selectedDeviceItem;

    private const string StartupRunName = "WinMouseFix";
    private const string LegacyStartupRunName = "WinMouseFixTray";

    public MouseFixApplicationContext()
    {
        _config = AppConfig.Load();

        NativeMethods.GetCursorPos(out _lastHardwarePoint);
        _controllerX = _lastHardwarePoint.X;
        _controllerY = _lastHardwarePoint.Y;
        _haveLastPoint = true;

        _rawInput = new RawInputListener();
        _rawInput.RawMouseInput += OnRawMouseInput;

        _mouseHook = new LowLevelMouseHook();
        _mouseHook.MouseEvent += OnLowLevelMouseEvent;

        _hotkeys = new HotkeyWindow();
        _hotkeys.ToggleRequested += (_, _) => ToggleEnabled();
        _hotkeys.ExitRequested += (_, _) => ExitThread();

        _appIcon = AppIcon.Load();

        _trayIcon = new NotifyIcon
        {
            Icon = _appIcon,
            Text = "WinMouseFix",
            Visible = true,
            ContextMenuStrip = _menu
        };

        BuildMenu();

        if (string.IsNullOrWhiteSpace(_config.SelectedDeviceName) && string.IsNullOrWhiteSpace(_config.SelectedVidPid))
        {
            BeginInvoke(() =>
            {
                MessageBox.Show(
                    "No target mouse has been selected yet. Choose your reversed gaming mouse from the device list.",
                    "WinMouseFix",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                SelectDevice();
            });
        }
    }

    private static void BeginInvoke(Action action)
    {
        var timer = new System.Windows.Forms.Timer { Interval = 200 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            timer.Dispose();
            action();
        };
        timer.Start();
    }

    private void BuildMenu()
    {
        _menu.Items.Clear();

        _enabledItem = new ToolStripMenuItem("Fix enabled   Ctrl+Alt+M")
        {
            Checked = _config.Enabled,
            CheckOnClick = true
        };
        _enabledItem.CheckedChanged += (_, _) =>
        {
            _config.Enabled = _enabledItem.Checked;
            SaveConfigAndRefreshMenu();
        };
        _menu.Items.Add(_enabledItem);

        _menu.Items.Add(new ToolStripSeparator());

        _selectedDeviceItem = new ToolStripMenuItem(GetSelectedDeviceMenuText())
        {
            Enabled = false
        };
        _menu.Items.Add(_selectedDeviceItem);

        _menu.Items.Add("Select mouse to fix...", null, (_, _) => SelectDevice());
        _menu.Items.Add("Show detected pointing devices", null, (_, _) => ShowDetectedDevices());

        _menu.Items.Add(new ToolStripSeparator());

        _invertXItem = new ToolStripMenuItem("Fix left/right axis")
        {
            Checked = _config.InvertX,
            CheckOnClick = true
        };
        _invertXItem.CheckedChanged += (_, _) =>
        {
            _config.InvertX = _invertXItem.Checked;
            SaveConfigAndRefreshMenu();
        };
        _menu.Items.Add(_invertXItem);

        _invertYItem = new ToolStripMenuItem("Fix up/down axis")
        {
            Checked = _config.InvertY,
            CheckOnClick = true
        };
        _invertYItem.CheckedChanged += (_, _) =>
        {
            _config.InvertY = _invertYItem.Checked;
            SaveConfigAndRefreshMenu();
        };
        _menu.Items.Add(_invertYItem);

        var modeMenu = new ToolStripMenuItem("Correction mode");
        var controllerModeItem = new ToolStripMenuItem("Selected-device smooth mode  (recommended)")
        {
            Checked = string.Equals(_config.Mode, "Controller", StringComparison.OrdinalIgnoreCase)
        };
        controllerModeItem.Click += (_, _) =>
        {
            ResetControllerPosition();
            _config.Mode = "Controller";
            SaveConfigAndRefreshMenu();
            MessageBox.Show(
                "Selected-device smooth mode is active. It rebuilds pointer movement from Raw Input so the selected reversed mouse can be corrected without reversing your other mouse or touchpad. If movement becomes strange, press Ctrl+Alt+M to disable or Ctrl+Alt+End to exit.",
                "WinMouseFix",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        };

        _strictModeItem = new ToolStripMenuItem("Strict selected-device mode  (safe but delayed)")
        {
            Checked = string.Equals(_config.Mode, "Strict", StringComparison.OrdinalIgnoreCase)
        };
        _strictModeItem.Click += (_, _) =>
        {
            _config.Mode = "Strict";
            SaveConfigAndRefreshMenu();
        };

        _smartModeItem = new ToolStripMenuItem("Old smart mode  (may not work on this PC)")
        {
            Checked = string.Equals(_config.Mode, "Smart", StringComparison.OrdinalIgnoreCase)
        };
        _smartModeItem.Click += (_, _) =>
        {
            ResetControllerPosition();
            _config.Mode = "Smart";
            SaveConfigAndRefreshMenu();
        };

        modeMenu.DropDownItems.Add(controllerModeItem);
        modeMenu.DropDownItems.Add(_strictModeItem);
        modeMenu.DropDownItems.Add(_smartModeItem);
        _menu.Items.Add(modeMenu);

        _menu.Items.Add(new ToolStripSeparator());

        _startupItem = new ToolStripMenuItem("Start with Windows")
        {
            Checked = IsStartupEnabled(),
            CheckOnClick = true
        };
        _startupItem.CheckedChanged += (_, _) => SetStartup(_startupItem.Checked);
        _menu.Items.Add(_startupItem);

        _menu.Items.Add("Open config folder", null, (_, _) => OpenConfigFolder());

        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("Exit   Ctrl+Alt+End", null, (_, _) => ExitThread());

        UpdateTrayText();
    }

    private void SaveConfigAndRefreshMenu()
    {
        _config.Save();
        BuildMenu();
    }

    private string GetSelectedDeviceMenuText()
    {
        string label = _config.SelectedDisplayName ?? _config.SelectedVidPid ?? "";
        if (string.IsNullOrWhiteSpace(label))
            return "Selected: none";

        label = label.Replace("\r", " ").Replace("\n", " ");
        if (label.Length > 85)
            label = label[..85] + "...";

        return "Selected: " + label;
    }

    private void SelectDevice()
    {
        using var form = new DeviceSelectorForm(_config);
        if (form.ShowDialog() == DialogResult.OK && form.SelectedMouseDevice != null)
        {
            MouseDeviceInfo device = form.SelectedMouseDevice;
            _config.SelectedDeviceName = device.DeviceName;
            _config.SelectedVidPid = device.VidPid;
            _config.SelectedDisplayName = device.VidPid ?? device.DeviceName;
            _config.Save();

            MessageBox.Show(
                "Selected device saved. Test manually before enabling Start with Windows.",
                "WinMouseFix",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            BuildMenu();
        }
    }

    private void ShowDetectedDevices()
    {
        var devices = DeviceManager.GetMouseDevices();
        if (devices.Count == 0)
        {
            MessageBox.Show("No raw-input pointing devices were detected.", "Detected devices");
            return;
        }

        string text = "Detected pointing devices:\r\n\r\n";
        for (int i = 0; i < devices.Count; i++)
        {
            MouseDeviceInfo d = devices[i];
            string marker = IsSelectedDevice(d.DeviceName) ? "  [SELECTED]" : "";
            text += $"{i + 1}. {d.DisplayName}{marker}\r\n\r\n";
        }

        MessageBox.Show(text, "Detected devices", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void OnRawMouseInput(object? sender, RawMouseEventArgs e)
    {
        if (e.IsAbsoluteMove)
            return;

        bool selected = IsSelectedDevice(e.DeviceName);
        lock (_activityLock)
        {
            _lastRawDeviceName = e.DeviceName;
            if (selected)
                _lastSelectedDeviceUtc = DateTime.UtcNow;
            else
                _lastOtherDeviceUtc = DateTime.UtcNow;
        }

        if (!_config.Enabled)
            return;

        if (string.Equals(_config.Mode, "Controller", StringComparison.OrdinalIgnoreCase))
        {
            ApplyControllerMove(e.X, e.Y, selected);
            return;
        }

        if (selected && string.Equals(_config.Mode, "Strict", StringComparison.OrdinalIgnoreCase))
            ApplyRawCorrection(e.X, e.Y);
    }

    private void OnLowLevelMouseEvent(object? sender, LowLevelMouseEventArgs e)
    {
        if (e.Message != LowLevelMouseHook.MouseMoveMessage)
            return;

        if (e.IsInjected)
            return;

        if (_config.Enabled && string.Equals(_config.Mode, "Controller", StringComparison.OrdinalIgnoreCase))
        {
            // In controller mode, normal hardware MOVE messages are suppressed.
            // Raw Input then rebuilds the cursor movement for every pointing device.
            // Button clicks and wheel messages are not suppressed.
            e.Handled = true;
            return;
        }

        if (!_haveLastPoint)
        {
            _lastHardwarePoint = e.Point;
            _haveLastPoint = true;
            return;
        }

        int dx = e.Point.X - _lastHardwarePoint.X;
        int dy = e.Point.Y - _lastHardwarePoint.Y;

        if (dx == 0 && dy == 0)
        {
            _lastHardwarePoint = e.Point;
            return;
        }

        bool shouldCorrect = false;

        if (_config.Enabled && string.Equals(_config.Mode, "Smart", StringComparison.OrdinalIgnoreCase))
        {
            lock (_activityLock)
            {
                DateTime now = DateTime.UtcNow;
                double selectedAgeMs = (now - _lastSelectedDeviceUtc).TotalMilliseconds;

                shouldCorrect = selectedAgeMs >= 0 &&
                                selectedAgeMs <= Math.Max(20, _config.SmartWindowMs) &&
                                _lastSelectedDeviceUtc >= _lastOtherDeviceUtc;
            }
        }

        if (shouldCorrect)
        {
            int correctedX = e.Point.X;
            int correctedY = e.Point.Y;

            if (_config.InvertX)
                correctedX = e.Point.X - (2 * dx);
            if (_config.InvertY)
                correctedY = e.Point.Y - (2 * dy);

            NativeMethods.SetCursorPos(correctedX, correctedY);
            _lastHardwarePoint = new NativeMethods.POINT(correctedX, correctedY);
        }
        else
        {
            _lastHardwarePoint = e.Point;
        }
    }


    private void ResetControllerPosition()
    {
        if (NativeMethods.GetCursorPos(out NativeMethods.POINT p))
        {
            lock (_controllerLock)
            {
                _controllerX = p.X;
                _controllerY = p.Y;
            }
            _lastHardwarePoint = p;
            _haveLastPoint = true;
        }
    }

    private void ApplyControllerMove(int rawX, int rawY, bool selected)
    {
        if (rawX == 0 && rawY == 0)
            return;

        double dx = rawX * _config.ControllerSensitivity;
        double dy = rawY * _config.ControllerSensitivity;

        // Selected device is the reversed mouse, so reverse its raw deltas.
        // Other pointing devices are rebuilt normally, so touchpad/wireless mouse should not become inverted.
        if (selected)
        {
            if (_config.InvertX)
                dx = -dx;
            if (_config.InvertY)
                dy = -dy;
        }

        int targetX;
        int targetY;

        lock (_controllerLock)
        {
            // Re-sync occasionally in case Windows, UAC, or another app moved the pointer.
            if (NativeMethods.GetCursorPos(out NativeMethods.POINT current))
            {
                double gap = Math.Abs(current.X - _controllerX) + Math.Abs(current.Y - _controllerY);
                if (gap > 120)
                {
                    _controllerX = current.X;
                    _controllerY = current.Y;
                }
            }

            _controllerX += dx;
            _controllerY += dy;

            targetX = (int)Math.Round(_controllerX);
            targetY = (int)Math.Round(_controllerY);
        }

        NativeMethods.SetCursorPos(targetX, targetY);
        _lastHardwarePoint = new NativeMethods.POINT(targetX, targetY);
        _haveLastPoint = true;
    }

    private void ApplyRawCorrection(int rawX, int rawY)
    {
        if (!NativeMethods.GetCursorPos(out NativeMethods.POINT p))
            return;

        int correctedX = p.X;
        int correctedY = p.Y;

        if (_config.InvertX)
            correctedX = p.X - (2 * rawX);
        if (_config.InvertY)
            correctedY = p.Y - (2 * rawY);

        NativeMethods.SetCursorPos(correctedX, correctedY);
        _lastHardwarePoint = new NativeMethods.POINT(correctedX, correctedY);
        _haveLastPoint = true;
    }

    private bool IsSelectedDevice(string deviceName)
    {
        if (string.IsNullOrWhiteSpace(deviceName))
            return false;

        if (!string.IsNullOrWhiteSpace(_config.SelectedDeviceName) &&
            string.Equals(deviceName, _config.SelectedDeviceName, StringComparison.OrdinalIgnoreCase))
            return true;

        if (!string.IsNullOrWhiteSpace(_config.SelectedVidPid) &&
            deviceName.IndexOf(_config.SelectedVidPid, StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        return false;
    }

    private void ToggleEnabled()
    {
        _config.Enabled = !_config.Enabled;
        ResetControllerPosition();
        _config.Save();
        BuildMenu();
    }

    private void UpdateTrayText()
    {
        string state = _config.Enabled ? "ON" : "OFF";
        string selected = string.IsNullOrWhiteSpace(_config.SelectedVidPid)
            ? "No mouse selected"
            : _config.SelectedVidPid;

        string text = $"WinMouseFix: {state} - {selected}";
        _trayIcon.Text = text.Length > 63 ? text[..63] : text;
    }

    private static string StartupKeyPath => @"Software\Microsoft\Windows\CurrentVersion\Run";

    private static bool IsStartupEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(StartupKeyPath, false);
            return key?.GetValue(StartupRunName) != null ||
                   key?.GetValue(LegacyStartupRunName) != null;
        }
        catch
        {
            return false;
        }
    }

    private static void SetStartup(bool enabled)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(StartupKeyPath, true);
            if (key == null)
                return;

            if (enabled)
            {
                string? exe = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exe))
                {
                    key.SetValue(StartupRunName, '"' + exe + '"');
                    key.DeleteValue(LegacyStartupRunName, false);
                }
            }
            else
            {
                key.DeleteValue(StartupRunName, false);
                key.DeleteValue(LegacyStartupRunName, false);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not change Startup setting:\r\n" + ex.Message, "Startup setting", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static void OpenConfigFolder()
    {
        Directory.CreateDirectory(AppConfig.ConfigDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = AppConfig.ConfigDirectory,
            UseShellExecute = true
        });
    }

    protected override void ExitThreadCore()
    {
        _config.Save();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _appIcon.Dispose();
        _menu.Dispose();
        _rawInput.Dispose();
        _mouseHook.Dispose();
        _hotkeys.Dispose();
        base.ExitThreadCore();
    }
}
