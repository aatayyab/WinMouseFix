using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public sealed class DeviceSelectorForm : Form
{
    private readonly ListBox _list = new();
    private readonly Label _hint = new();
    private readonly Button _refresh = new();
    private readonly Button _useSelected = new();
    private readonly Button _cancel = new();
    private readonly AppConfig _config;

    private List<MouseDeviceInfo> _devices = new();

    public MouseDeviceInfo? SelectedMouseDevice { get; private set; }

    public DeviceSelectorForm(AppConfig config)
    {
        _config = config;

        Text = "Select mouse to fix";
        Icon = AppIcon.Load();
        Width = 900;
        Height = 520;
        StartPosition = FormStartPosition.CenterScreen;
        MinimizeBox = false;
        MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.Sizable;

        _hint.Text = "Select the mouse whose movement is reversed. The app will try to fix only the selected device. If you are unsure, unplug/replug the gaming mouse and click Refresh.";
        _hint.Dock = DockStyle.Top;
        _hint.Height = 52;
        _hint.Padding = new Padding(10);

        _list.Dock = DockStyle.Fill;
        _list.Font = new Font(FontFamily.GenericMonospace, 9f);
        _list.HorizontalScrollbar = true;
        _list.IntegralHeight = false;

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8)
        };

        _useSelected.Text = "Use selected device";
        _useSelected.Width = 150;
        _useSelected.Click += (_, _) => UseSelected();

        _cancel.Text = "Cancel";
        _cancel.Width = 90;
        _cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        _refresh.Text = "Refresh";
        _refresh.Width = 90;
        _refresh.Click += (_, _) => LoadDevices();

        buttons.Controls.Add(_useSelected);
        buttons.Controls.Add(_cancel);
        buttons.Controls.Add(_refresh);

        Controls.Add(_list);
        Controls.Add(_hint);
        Controls.Add(buttons);

        Load += (_, _) => LoadDevices();
    }

    private void LoadDevices()
    {
        _devices = DeviceManager.GetMouseDevices();
        _list.Items.Clear();

        if (_devices.Count == 0)
        {
            _list.Items.Add("No raw-input mouse devices were detected.");
            return;
        }

        foreach (MouseDeviceInfo device in _devices)
        {
            bool selected = IsCurrentlySelected(device);
            string prefix = selected ? "[CURRENT] " : "";
            string targetHint = device.VidPid == "VID_1BCF&PID_08A0" ? " [YOUR GAMING MOUSE VID/PID?]" : "";
            _list.Items.Add(prefix + device.DisplayName + targetHint);
        }

        int selectedIndex = _devices.FindIndex(IsCurrentlySelected);
        if (selectedIndex >= 0)
            _list.SelectedIndex = selectedIndex;
        else if (_devices.Count == 1)
            _list.SelectedIndex = 0;
        else
        {
            int gamingIndex = _devices.FindIndex(d => d.VidPid == "VID_1BCF&PID_08A0");
            if (gamingIndex >= 0)
                _list.SelectedIndex = gamingIndex;
        }
    }

    private bool IsCurrentlySelected(MouseDeviceInfo device)
    {
        if (!string.IsNullOrWhiteSpace(_config.SelectedDeviceName) &&
            string.Equals(device.DeviceName, _config.SelectedDeviceName, StringComparison.OrdinalIgnoreCase))
            return true;

        if (!string.IsNullOrWhiteSpace(_config.SelectedVidPid) &&
            !string.IsNullOrWhiteSpace(device.VidPid) &&
            string.Equals(device.VidPid, _config.SelectedVidPid, StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    private void UseSelected()
    {
        if (_devices.Count == 0 || _list.SelectedIndex < 0 || _list.SelectedIndex >= _devices.Count)
        {
            MessageBox.Show(this, "Please select a pointing device first.", "No device selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SelectedMouseDevice = _devices[_list.SelectedIndex];
        DialogResult = DialogResult.OK;
        Close();
    }
}
