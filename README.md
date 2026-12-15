# WinMouseFix

WinMouseFix is a lightweight Windows utility that detects connected pointing devices, lets users select one mouse, and corrects reversed cursor movement without affecting touchpads or other mice[cite: 11].

## Download

Use the **Releases** section of this GitHub repository to download the compiled WinMouseFix application:
* [WinMouseFix v1.0.1 Release Page](https://github.com/aatayyab/WinMouseFix/releases/tag/v1.0.1)[cite: 10, 11]

## Requirements

- Windows 10 or Windows 11
- Microsoft .NET 8 Desktop Runtime x64[cite: 11]

## How to Install and Run When Windows Starts

### Step 1: Install .NET Desktop Runtime 8.0 (x64)
1. Open the official [.NET 8.0 Download Page](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)[cite: 10].
2. Under **.NET Desktop Runtime 8.0.34** (in the **Windows** row under **Installers**), click **x64** to download the ~57 MB installer (`Microsoft .NET Windows Desktop Runtime 8.0_8.0.34_Machine_X64_burn_en-US.exe` / `windowsdesktop-runtime-8.0.34-win-x64.exe`)[cite: 5, 10].
3. Double-click the downloaded `.exe` file, approve any prompt, and click **Install** to finish[cite: 10].

![Click x64 under .NET Desktop Runtime 8.0](docs/assets/guide/01-dotnet-x64.png)[cite: 10]

### Step 2: Download and Extract WinMouseFix
1. Open the [WinMouseFix v1.0.1 Release Page](https://github.com/aatayyab/WinMouseFix/releases/tag/v1.0.1)[cite: 10].
2. Under **Assets**, download **`WinMouseFix-1.0.1-x64.zip`** (~214 KB)[cite: 8, 9, 10].
3. Extract the archive into a folder so you have **`WinMouseFix.exe`** (316 KB) ready to run[cite: 8, 10].

![Download WinMouseFix-1.0.1-x64.zip from Releases](docs/assets/guide/02-github-release-zip.png)[cite: 10]

![Extracted WinMouseFix.exe in Downloads](docs/assets/guide/03-extract-exe.png)[cite: 10]

### Step 3: Select and Fix Your Mouse
1. Run **`WinMouseFix.exe`** and locate the **WinMouseFix** icon in the Windows system tray (near the clock)[cite: 10].
2. Right-click the **WinMouseFix** tray icon and click **Select mouse to fix...**[cite: 10].

![WinMouseFix icon in Windows system tray](docs/assets/guide/05-tray-icon.png)[cite: 10]

![Right-click tray icon and click Select mouse to fix](docs/assets/guide/06-select-mouse.png)[cite: 10]

3. Select your target mouse (for example, **GAMING MOUSE**) and click **Use selected device**[cite: 10].
4. Click **OK** on the confirmation dialog once your mouse movement is saved and fixed[cite: 10].

![Select your mouse and click Use selected device](docs/assets/guide/07-select-gaming-mouse.png)[cite: 10]

![Confirmation dialog](docs/assets/guide/08-confirmation.png)[cite: 10]

### Step 4: Start WinMouseFix Automatically With Windows
You can enable auto-start using either the tray menu (after selecting and saving your device first) or a single PowerShell command[cite: 10]:

1. Click the Windows **Start** button, type **`powershell`**, and press **Enter**[cite: 10].
2. Copy and paste this command into PowerShell and press **Enter** (adjust the path if `WinMouseFix.exe` is stored outside `Downloads`):

```powershell
$s=(New-Object -ComObject WScript.Shell).CreateShortcut("$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Startup\WinMouseFix.lnk");$s.TargetPath="$HOME\Downloads\WinMouseFix.exe";$s.WorkingDirectory="$HOME\Downloads";$s.Save();Write-Host "Added WinMouseFix.exe to Startup!" -ForegroundColor Green
```[cite: 8, 10]

![Open PowerShell from Start Menu](docs/assets/guide/04-powershell-startup.png)[cite: 10]

3. Restart Windows—**WinMouseFix** will start in the system tray and apply your saved mouse fix automatically[cite: 10].

## Main features

- Select the exact mouse that needs correction
- Fix left/right, up/down, or both axes
- Smooth selected-device correction mode
- Leaves other mice and touchpads unchanged
- Runs quietly in the Windows notification area
- Emergency shortcuts:
  - `Ctrl + Alt + M` — enable or disable correction
  - `Ctrl + Alt + End` — close WinMouseFix immediately[cite: 11]

## Website and brochure

The public website is stored in the `docs` folder.
The brochure and logo are stored in the `brochure` folder[cite: 11].

## Contributing

Anyone may fork this repository, amend the source code, and send a pull request.
Only changes accepted by the repository owner become part of the official WinMouseFix version.

Do not submit compiled EXE or DLL files in pull requests. Submit source-code changes only[cite: 11].

## Contact

Amir Ali Tayyab
Email: `aatayyab@yahoo.com`
Phone: `+1-407-434-1786`[cite: 11]

## Included compiled release

The `release-upload/WinMouseFix-1.0.1-x64.zip` file contains the actual compiled `WinMouseFix.exe` and the required user instructions.

This is the framework-dependent x64 edition, so destination users must install Microsoft .NET 8 Desktop Runtime x64[cite: 11].
