# StarKitchenDemo (SP742 WPF, .NET 8)

WPF desktop app for **Star Micronics SP742 (SP700 series)** over Ethernet on Windows 11.
It prints an endless stream of **news** (RSS) and/or a **stored logo** image, can **cut**, (optionally) **beep** via the DK port,
shows **online/offline** status, and includes a fun **rhythm** mode that “plays” the printer (impact/feeds/cutter/buzzer).

---

## Features

- ✅ Connect to SP742 over TCP/IP (Ethernet)
- ✅ Endless **News** feed (RSS)
- ✅ Endless **Logo** printing (using printer’s NV logo slot)
- ✅ **Auto-cut** toggle with configurable feed lines (avoid slicing through text)
- ✅ **Beep** (internal buzzer if present; otherwise DK pulse for external buzzer/drawer)
- ✅ **Online/Offline** indicator
- ✅ **Rhythm** mode (pattern + BPM, uses fast command path)
- ✅ Crash logging to `%LOCALAPPDATA%\StarKitchenDemo\error.log`

---

## Requirements

- **Windows 11**
- **.NET 8 SDK** (CLI + runtime) — verify with:
  ```powershell
  dotnet --version
- Star SP742 (SP700 series) connected to your LAN with a static IP
- Optional: an external DK buzzer or cash drawer on the RJ-11/RJ-12 DK port (many SP742 units have no internal buzzer)

NuGet dependencies (already in the project)
- StarMicronics.StarIO.Desktop 2.12.0
- StarMicronics.StarIOExtension.Desktop 1.10.0
- System.ServiceModel.Syndication 9.0.9
- System.Threading.Channels **9.0.9`

You may see NU1701 warnings because the Star packages target .NET Framework. They work fine with net8.0-windows.

##Build & Run (VS Code or PowerShell)
From the project root:
  ```powershell
  dotnet restore
  dotnet build
  dotnet run
