# 🖥️ Turing Monitor
Windows (WPF) application for hardware monitoring on small USB screens of the **Turing Smart Screen** type.
Displays CPU/GPU load, RAM, disk, network and clock - either in the built-in dashboard or in one of the themes compatible with the [turing-smart-screen-python](https://github.com/mathoudebine/turing-smart-screen-python) project.

<p align="center">
  <img src=".github/app-window.png" alt="Turing Monitor application window" height="260">
  <img src=".github/dashboard.png" alt="Turing Monitor running the built-in dashboard on a 3.5&quot; screen" height="260">
</p>

> [!WARNING]
> **Tested exclusively on a 3.5" IPS "V2" screen** (CH340 chip, `VID_1A86&PID_5722`, identifier `USB35INCHIPSV2`, native resolution 320×480).
> The application implements only the **Rev A** communication protocol - other hardware variants (Rev B/C/D, WeAct A/B and other screen sizes) **are not supported**, even though `data/themes` contains ready-made themes for larger screens too (5", 8", 8.8", etc.) - those will only display correctly on a screen of the matching physical size.

## Download
Check GitHub Releases: https://github.com/sefinek/turing-monitor/releases  
Pick `win-x64` for x64 PCs or `win-arm64` for Windows on ARM. ARM64 builds are untested.

The `setup.exe` installer requires administrator rights and installs to Program Files by default. It downloads and installs the .NET 11 Desktop Runtime if needed. For a portable copy, use the standard ZIP if you already have the runtime or the `standalone` ZIP to get a bundled copy.

Once the package is available in winget, use this command.
```
winget install Sefinek.TuringMonitor
```

## Features
- **Dashboard** - two built-in, ready-to-use layouts with CPU, RAM, GPU, disk and network, no theme selection required. Layout 2 (default) shows disk, download and upload as large tiles, layout 1 is the compact one with a disk progress bar.
- **Themes** - support for `theme.yaml` files compatible with turing-smart-screen-python (static images/text, progress bars, radial indicators, dynamic text).
- **Hardware sensors** - CPU (load, clock, temperature), GPU (NVIDIA / AMD / Intel via [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)), RAM, disk, network.
- **Photo screens** - a photo with a clock and a small animation while Windows is locked, and an "Offline" photo after Stop or shutdown. Point the app at a photo folder to get a slideshow, otherwise a built-in cat photo is shown. Speech bubbles can show your own texts from `captions.txt` and `captions-offline.txt` in `%APPDATA%\TuringMonitor` (editable from the Photos settings), one per line, lines starting with `#` are ignored. Files with the same names in the photo folder take precedence. Built-in cat captions in Polish and English are enabled by default.
- **Live preview** in the application window + a "Live readings" panel with raw readings.
- **System tray** - minimize to tray, autostart with Windows, automatic reconnect after the screen is disconnected.
- **"Away mode"** - optionally closes the application automatically when no screen is connected or there's no active wired Ethernet connection.
- **Update checking** - optional, queries this repository's GitHub Releases on startup.

## Fan controller
Optionally, the app sends CPU and GPU temperatures to an ESP32 fan controller and shows the fan speed on built-in dashboard 2. Off by default. The fans are controlled while the app runs, independently of the display and the Start/Stop buttons. Select the ESP32 COM port in the **Fan Controller** settings tab and save, which also has the fan curve, a serial monitor and charts of the history recorded by the controller, with CSV export. The lighting of the fans is set there too: RGB and ARGB effects, ready-made themes and your own presets, with a live preview. The time servers of the controller (Polish ones by default for users in Poland) and its Wi-Fi can be set up there too, it then serves its own web page with charts. The firmware and wiring are in [esp32-cooling-pad](https://github.com/sefinek/esp32-cooling-pad).

## Requirements
- Windows build 19041 (Windows 10 version 2004) or newer. The ARM64 installer requires Windows 11 (build 22000 or newer).
- .NET 11 Desktop Runtime. The installer and winget install it if needed, and the `standalone` ZIP bundles it. See the [.NET 11 supported OS versions](https://github.com/dotnet/core/blob/main/release-notes/11.0/supported-os.md) for Microsoft's runtime support policy.
- A **Turing Smart Screen 3.5" (Rev A)** connected via USB
- Running as **administrator** is required for CPU temperature readings to work (a limitation of the LibreHardwareMonitor driver) - without elevated rights the application works normally, but this one value stays unavailable. Settings has a "Run as administrator" autostart option that registers a scheduled task to launch the app elevated at logon, so you don't need to click through a UAC prompt every time.

## Themes
The `data/themes` directory contains themes in the format used by the turing-smart-screen-python project. The selection list marks themes with a size other than 320×480 with a ⚠️ icon - those will render incorrectly on a `3.5"` screen.
Some themes also use stat categories (e.g. `UPTIME`, `CUSTOM`, `WEATHER`, `PING`) that the current version of `ThemeEngine` doesn't support yet - the corresponding widgets will stay empty in that case.

Dates and times follow the `FORMAT` of the theme (`short`, `medium`, `long`, `full` or a custom pattern) and the language selected in the settings.

The `NotoColorEmoji` font is not shipped, because no bundled theme uses it. If your own theme needs it, copy its folder from [`data/fonts`](data/fonts) into `data/fonts` next to the application.

Some fonts known from turing-smart-screen-python are not included: `digital` and `geforce` because their licenses do not allow it, and `SourceHanSansCN`, `GlowSansSC-Compressed`, `BoutiqueBitmap9x9`, `Cubic_11` and `misaki` because no bundled theme uses them. A theme that needs one of them falls back to a monospace font until you add it to `data/fonts` yourself.

## License
Turing Monitor's source code is released under the [MIT License](LICENSE).

The [bundled cat photo](data/photos/default-cat.jpg) is © 2026 [Sefinek](https://sefinek.net). All rights reserved.

The libraries, fonts and themes bundled with the application have their own licenses. They are listed in `THIRD-PARTY-NOTICES.txt` next to the application, with their license texts in the `licenses` folder.
