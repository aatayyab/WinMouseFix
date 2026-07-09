using System;
using System.IO;
using System.Text.Json;

public sealed class AppConfig
{
    public bool Enabled { get; set; } = true;
    public bool InvertX { get; set; } = true;
    public bool InvertY { get; set; } = true;

    // Strict = raw-input only; most device-specific, but may feel delayed.
    // Smart = low-level smooth correction gated by the selected raw-input device.
    // Controller = suppress normal mouse MOVE events and rebuild cursor movement from Raw Input.
    public string Mode { get; set; } = "Controller";

    // How recently the selected device must have generated Raw Input before
    // the smooth low-level hook is allowed to correct the cursor.
    public int SmartWindowMs { get; set; } = 90;

    // Multiplier used only in Controller mode. 1.0 is normal raw-delta speed.
    public double ControllerSensitivity { get; set; } = 1.0;

    public string? SelectedDeviceName { get; set; }
    public string? SelectedVidPid { get; set; }
    public string? SelectedDisplayName { get; set; }

    public static string ConfigDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "WinMouseFix");

    private static string LegacyConfigDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "WinMouseFixTray");

    public static string ConfigPath => Path.Combine(ConfigDirectory, "config.json");
    private static string LegacyConfigPath => Path.Combine(LegacyConfigDirectory, "config.json");

    public static AppConfig Load()
    {
        try
        {
            string? sourcePath = null;

            if (File.Exists(ConfigPath))
                sourcePath = ConfigPath;
            else if (File.Exists(LegacyConfigPath))
                sourcePath = LegacyConfigPath;

            if (sourcePath == null)
                return new AppConfig();

            string json = File.ReadAllText(sourcePath);
            AppConfig config = JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();

            // Preserve settings from the earlier WinMouseFixTray builds.
            if (!string.Equals(sourcePath, ConfigPath, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    config.Save();
                }
                catch
                {
                    // The app can still run even if migration cannot be written.
                }
            }

            return config;
        }
        catch
        {
            return new AppConfig();
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(ConfigDirectory);
        string json = JsonSerializer.Serialize(this, new JsonSerializerOptions
        {
            WriteIndented = true
        });
        File.WriteAllText(ConfigPath, json);
    }
}
