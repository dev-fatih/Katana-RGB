# Katana RGB

[![Release](https://img.shields.io/github/v/release/dev-fatih/Katana-RGB?style=flat-square&color=E5253F)](https://github.com/dev-fatih/Katana-RGB/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue?style=flat-square)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D6?style=flat-square)](#compatibility)
[![Background RAM](https://img.shields.io/badge/Background%20Usage-0%20MB%20RAM%20%7C%200%25%20CPU-22C55E?style=flat-square)](#why-i-built-this)

An ultra-lightweight, native Windows **MSI Center Mystic Light alternative** for **MSI Katana** (and compatible **MS-1565** 4-zone RGB) laptops — featuring a **near 1:1 familiar Mystic Light interface** with **zero background services, zero crashes, and zero performance overhead**.

![Katana RGB Interface](docs/screenshot.png)

> Designed to feel immediately familiar if you are coming from MSI Center Mystic Light — same profiles, same 6 lighting effects, same clean dark aesthetic, plus an interactive live 4-zone preview and brightness slider — without `LEDKeeper2.exe` eating your CPU or RAM.

---

## Download

Grab the latest prebuilt binary from the [**Releases**](https://github.com/dev-fatih/Katana-RGB/releases/latest) page:

| Package | Size | Requirement | Best For |
|---|---|---|---|
| [**`KatanaRGB-win-x64-standalone.zip`**](https://github.com/dev-fatih/Katana-RGB/releases/latest/download/KatanaRGB-win-x64-standalone.zip) *(Recommended)* | ~56 MB | None (single `.exe`) | Most users — unzip and run immediately, no .NET install needed |
| [**`KatanaRGB-win-x64.zip`**](https://github.com/dev-fatih/Katana-RGB/releases/latest/download/KatanaRGB-win-x64.zip) *(Lightweight)* | ~102 KB | [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0) | Users who already have .NET 10 installed |

> **Windows SmartScreen Note:** Because this is an unsigned open-source binary, Windows SmartScreen may show *"Windows protected your PC"* on first run. Click **More info → Run anyway**, verify the **SHA256 checksum** listed on the Release page, or build directly from source below.

---

## Why I Built This

MSI Center's **Mystic Light** module (`LEDKeeper2.exe`, `Mystic_Light_Service`, `LightKeeperService`) is notorious on MSI laptops for:
- Continuously waking CPU cores in the background (`LEDKeeper2` high CPU / idle temperature and battery drain),
- Consuming **~100–340 MB of RAM** along with MSI Center background processes just to keep keyboard lights configured,
- Crashing unexpectedly (`KERNELBASE.dll` / `0xe0434352`) and causing micro-stutters in games.

**Katana RGB** lets you control your MSI Katana keyboard RGB **without MSI Center** by talking directly to the keyboard's USB HID controller (`VID_1462 & PID_1601`) and writing your lighting configuration straight into the keyboard's **onboard flash memory (`0xA0`)**.

- **0 MB RAM & 0% CPU when closed** — no background services, no tray bloat, no startup apps.
- **Persists across reboots** — once you click **Apply**, the keyboard remembers your lighting on its own.
- **No Administrator privileges required** — communicates cleanly via standard Windows HID Feature Reports (`hid.dll`).
- **Zero third-party dependencies** — pure C# / WPF (.NET 10) with native Win32 P/Invoke.

---

## Features

- **3 Independent Profiles** (`Profile 1`, `Profile 2`, `Profile 3`) saved locally in `%AppData%\KatanaRGB\profiles.json`
- **All 6 Hardware Lighting Modes:**
  - `Steady` — single solid color across the keyboard
  - `Breath` — smooth breathing animation (Rainbow or custom 4-color palette)
  - `Color Cycle` — continuous spectrum or custom color cycle
  - `Wave` — flowing wave animation with directional control
  - `Customize` — individual color per zone (**Zone 1 – Zone 4**)
  - `Off` — completely disables keyboard backlighting
- **Color Settings:** Rainbow mode or 4 customizable color swatches with built-in RGB / HEX color picker & quick presets
- **Interactive 4-Zone Live Preview Bar** — click any zone directly to pick its color
- **Light Speed:** `Slow` · `Medium` · `Fast` (auto-calibrated per mode and color count so Breath, Color Cycle, and Wave all animate smoothly)
- **Wave Direction:** Left (`<`) or Right (`>`)
- **Brightness Control:** `10% – 100%`
- **Onboard Flash Persistence Toggle:** Save directly to the keyboard microcontroller (`0xA0`)

---

## Compatibility

Works on any MSI laptop equipped with the **MSI MysticLight MS-1565 4-Zone USB HID keyboard controller** (`VID_1462 & PID_1601`), including:
- **MSI Katana 15** (B12V, B13V — e.g., B13VGK, B13VEK, B13VFK)
- **MSI Katana 17** (B12V, B13V)
- **MSI Pulse / Sword / Crosshair / Cyborg** models sharing the `1462:1601` 4-zone RGB controller

> **Note:** Not compatible with single-color red backlit keyboards or SteelSeries per-key RGB keyboards (`VID_1038`).

### Quick Compatibility Check (PowerShell)
Run this in PowerShell to verify if your laptop uses the supported controller:

```powershell
Get-PnpDevice -Class HIDClass -Status OK | Where-Object { $_.InstanceId -match 'VID_1462&PID_1601' }
```

If a device appears, **Katana RGB** is 100% compatible with your laptop!

*Tested Katana RGB on another MSI laptop model? Feel free to [open an Issue](https://github.com/dev-fatih/Katana-RGB/issues) and share your model so it can be added to the confirmed compatibility list.*

---

## Recommended Setup

1. Uninstall the **Mystic Light** feature module inside **MSI Center → Feature Sets** (so `LEDKeeper2.exe` stops overriding your keyboard lighting and wasting CPU/RAM).
2. Download the latest release from the [Releases](https://github.com/dev-fatih/Katana-RGB/releases) page (or build from source below).
3. Launch `KatanaRGB.exe`, pick your effect/colors, click **Apply**, and close the app. Your keyboard lighting is now stored in hardware flash with **zero background resource usage**.

---

## Building from Source

### Prerequisites
- Windows 10 / 11 (x64)
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or `.NET 10 Windows Desktop Runtime` to run the prebuilt binary)

### Build Commands
```powershell
git clone https://github.com/dev-fatih/Katana-RGB.git
cd Katana-RGB
dotnet build -c Release
```

The compiled executable will be at:
```text
bin\Release\net10.0-windows\KatanaRGB.exe
```

---

## Protocol Credits

Built on community reverse-engineering of the **MSI MysticLight MS-1565 (`1462:1601`)** 64-byte USB HID Feature Report protocol (`Report ID 0x02`), inspired by OpenRGB's `MSIKeyboard1565Controller` and `natanalt` / `msi-katana-rgb`.

---

## License

This project is licensed under the [MIT License](LICENSE).
