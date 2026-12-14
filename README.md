# DS5DongleTray

DS5DongleTray is a small Windows notification-area app for DS5Dongle. It reads the connected DualSense battery level, firmware version, and Bluetooth RSSI. It also provides a settings window for DS5Dongle firmware config.

DS5DongleTray is intended to work with the [original DS5Dongle firmware](https://github.com/awalol/DS5Dongle) as long as the dongle exposes the existing host config reports used by the web config page. Original firmware gets official release checking and download-only update assistance; custom firmware also enables tray-assisted flashing when the version contains `-custom`.

### Supported Firmware

| Firmware | Config layout | Support |
| --- | --- | --- |
| v0.8.0 (official release) | config v5, 24-byte body | Full: all settings in the Firmware tab |
| v0.7.x (v0.7.2 / v0.7.2-hotfix) | config v5, 19-byte body | Core settings; v0.8.0+ controls are disabled |
| Newer upstream builds (post-v0.8.0 master) | config v5, longer body | Treated as v0.8.0; fields the tray does not know are read and written back unchanged |

Both layouts report `config_version = 5`, so the tray detects the layout from the firmware version string (and the config bytes for `dev`/SHA builds). The detected layout is shown at the bottom of the Firmware tab. See [docs/host-protocol.md](docs/host-protocol.md) for details.

Release executables are self-contained Windows x64 builds, so installing the .NET Desktop Runtime separately is not required.

## Download

Download one of these files from the latest GitHub Release:

- `DS5DongleTray-<tag>-win-x64.exe`

SHA256 checksum files are also attached:

- `DS5DongleTray-<tag>-win-x64.exe.sha256`

## Usage

1. Run the downloaded `.exe`.
2. If Windows SmartScreen appears, choose `More info`, then `Run anyway`.
3. DS5DongleTray starts in the Windows notification area / system tray.
4. If the icon is hidden, open the tray overflow arrow near the taskbar clock.
5. Right-click the DS5DongleTray icon to open the menu.

The tray menu shows battery, firmware version, RSSI, and audio state (whether the controller microphone and speaker are actually active) when the dongle is connected. If the dongle is not found and the last read config had `Wake host on PS press` enabled, the tooltip notes that the dongle may be in keyboard-only wake standby (it enumerates as a keyboard until the controller reconnects). It also provides:

- `Refresh now`
- `Settings...`
- `Open Config Page` (opens https://ds5-0.8.awalol.eu.org, or https://ds5.awalol.eu.org when v0.7.x firmware was detected)
- `Open GitHub Repository`
- `Exit`
- `Update Firmware...`

## Language

The whole UI (tray menu and tooltip, Settings window tabs and item tooltips, status messages and dialogs, overlay, firmware and app update windows) is available in 8 languages:

| Code | Language |
| --- | --- |
| `en` | English (default fallback) |
| `ko` | 한국어 |
| `ru` | Русский |
| `zh-Hans` | 简体中文 |
| `zh-Hant` | 繁體中文 |
| `fr` | Français |
| `es` | Español |
| `ja` | 日本語 |

The language follows the Windows display language. Chinese is shown in Traditional characters for zh-TW, zh-HK, zh-MO and zh-Hant, and in Simplified characters for every other Chinese locale (zh-CN, zh-SG, zh-Hans). Any other Windows language uses English. The Firmware tab wording for ru, zh-Hans and fr follows the official web config page.

To override the language, start the app with `--lang` (case-insensitive; `--lang=ko` also works):

```powershell
.\DS5DongleTray.exe --lang ko
.\DS5DongleTray.exe --lang ru
.\DS5DongleTray.exe --lang zh-hans   # also zh-cn, zh-sg, zh
.\DS5DongleTray.exe --lang zh-hant   # also zh-tw, zh-hk, zh-mo
.\DS5DongleTray.exe --lang en
```

The strings are compiled into the exe, so a single-file publish does not create language folders. Saved profiles use the same English JSON keys in every language, and the built-in profile is always named `Default`.

## Overlay

DS5DongleTray can show a small, click-through battery overlay near the top-right of the primary display. Overlay triggers are configurable in `Settings...` > `Overlay`:

- Battery is low
- PS button is pressed
- Charging state changes
- Tray icon is left-clicked

The low-battery threshold and display duration are also configurable. DS5DongleTray uses lightweight 100 ms input-report polling for overlay triggers and caches that input report battery state for faster tray updates. Input-report polling can be disabled by turning off the overlay triggers that need it.

## General Settings

`Settings...` > `General` can enable DS5DongleTray at Windows sign-in for the current user. This uses the current user's Windows `Run` registry key and does not require administrator rights.

General settings can also enable automatic firmware and app update checks. DS5DongleTray checks once shortly after startup, then at most once per day. Available updates are shown quietly in the tray menu as `Update available: <tag>` or `App update available: <tag>`; up-to-date results are hidden.

Audio Guard / Audio Check is tracked as a planned feature for detecting DS5Dongle speaker and microphone default-device issues.

## Settings Window

The tray menu opens a settings window whose Firmware tab follows the official v0.8 web config page (Feedback output, Performance, GPIO integration, Power & indicators, Compatibility). It can apply the commonly used official config-v5 fields:

- Haptics gain
- Speaker gain
- Adaptive-trigger reduction
- Inactive disconnect time
- Disable Pico LED
- Wake host on PS press
- Microphone / speaker routing: Auto, Built-in, Headphone, Disabled (v0.7.x: Auto, Disabled)
- Polling rate mode: 250 Hz, 500 Hz, 1000 Hz, Real-time (v0.7.x: 250 Hz, 500 Hz, Real-time)
- Audio buffer length
- Controller mode
- Enable USB serial number

v0.8.0+ firmware also enables:

- Lock volume (Feedback output; ignore volume settings from games or software)
- Single packet mode (Performance; default is double packet)
- Disconnect on dock (Power & indicators)
- Status GPIO pin and mode in `GPIO integration` (`High while connected` / `200ms pulse on connect`; the mode is disabled while the pin is `Disabled (255)`)

Settings are applied to RAM immediately with `0xF6 + 0x01`, then read back with `0xF7`; the form shows the values the firmware actually accepted. If the firmware rejects a status GPIO pin (board-reserved or unavailable), it falls back to `Disabled (255)` and the status line says so. Use `Save` to persist settings across reboots. Changes to USB descriptor fields (polling rate class, controller mode, USB serial number, wake, keyboard interface) prompt for `Reconnect USB` after saving. Speaker/headset volume remains under OS or official web-config control, matching the official web UI.

The tray writes back every config byte it read, changing only the fields shown in the form. Settings it does not expose, such as the keyboard interface switch used by button shortcuts (offset 14), button remaps (`0xFA`) and shortcut slots (`0xFB`), stay as configured in the web config page. The old `PS button shortcut for Xbox Guide` option was removed: on v0.8.0 that byte became the keyboard interface switch, and shortcuts are configured in the web config page.

The Firmware tab also supports profiles and a `Reset Defaults` action. The built-in `Default` profile uses the firmware's own reset values: haptics gain 1.00, speaker gain 2, trigger reduction Auto, haptics buffer 48, inactive time 30 minutes, 500 Hz polling, controller mode Auto, microphone/speaker Auto, and all toggles off. `Reset Defaults` keeps the device's other config bytes and the status GPIO wiring. `Save current` stores the current settings as a named preset, `Load` copies a preset into the controls, and `Delete` removes a saved user preset. Presets saved by earlier tray versions are migrated on load (for example, `Disable microphone` becomes `Disabled`, and the old `Real-time` polling value maps to Real-time on v0.8.0). Profiles are stored in the same per-user settings file as the overlay options.

## Firmware Update

`Update Firmware...` checks releases from the matching firmware channel. Original firmware checks [awalol/DS5Dongle](https://github.com/awalol/DS5Dongle) and can download the latest official `.uf2` for manual BOOTSEL flashing. Custom firmware checks [jaein4722/DS5Dongle](https://github.com/jaein4722/DS5Dongle), can install a selected local `.uf2`, and can ask supported firmware to reboot into UF2 bootloader mode.

The release asset is chosen from the standard Pico 2 W build only: `ds5-bridge.uf2` or `ds5-bridge-v<version>.uf2`. Board and build variants such as `-debug`, `-picow`, or `-waveshare` are never selected; if a release has no standard asset, the check reports an error instead of guessing.

Automated flashing requires firmware with the custom `0xF6 + 0x04` bootloader command. The official v0.8.0 release does not include it. The app enables flash actions only when the connected firmware version contains `-custom`; original firmware uses download-only update assistance.

## App Update

`Update App...` checks [jaein4722/DS5DongleTray](https://github.com/jaein4722/DS5DongleTray) releases. It can download the latest self-contained Windows exe, verify the SHA256 checksum when the release provides one, and replace the current exe by launching a temporary `.cmd` helper after DS5DongleTray exits. If the current exe directory is not writable, the app falls back to download-only mode.

## Firmware Protocol

The tray app talks to DS5Dongle through HID feature reports, using the same style as the web config page. Battery status is read from the normal `0x01` controller input report. See [docs/host-protocol.md](docs/host-protocol.md) for the report IDs and payloads.

The overlay idea was inspired by [PixelIndieDev/DualSenseBatteryMonitor](https://github.com/PixelIndieDev/DualSenseBatteryMonitor), but DS5DongleTray keeps its implementation in the existing Windows Forms tray app.

## Development

Requirements for building from source:

- Windows 10 or newer
- .NET 8 SDK

Build:

```powershell
dotnet restore
dotnet build -c Release
```

Start the tray app from source:

```powershell
dotnet run --project .\src\DS5DongleTray\DS5DongleTray.csproj -c Release
```

Run one diagnostic poll and exit:

```powershell
dotnet run --project .\src\DS5DongleTray\DS5DongleTray.csproj -c Release -- --once
```

Tagged releases are built by GitHub Actions.

## Known Limitations

- DualSense reports battery in coarse 10% steps.
- Battery field interpretation follows Sony's upstream Linux `hid-playstation` driver.
- Replacement batteries may still show normal-looking percentages because values are controller-reported estimates, not direct mAh measurements.
- `Complete` is displayed as 100% even if the raw DualSense battery level is lower.
- Battery is shown as unknown when the controller is disconnected or no `0x01` input report is observed during polling.
- The PS button overlay trigger depends on observing the button in the input report polling window, so very short presses may be missed.
- The custom firmware update flow only works with firmware that implements the custom bootloader command.
- This tray app is Windows only.
