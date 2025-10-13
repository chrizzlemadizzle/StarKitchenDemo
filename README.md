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
