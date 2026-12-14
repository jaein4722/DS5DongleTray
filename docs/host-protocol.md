# DS5Dongle Host Protocol

DS5DongleTray communicates with the DS5Dongle Pico firmware through HID feature reports for management/config commands, and reads battery status from the normal DualSense-compatible `0x01` controller input report. The firmware appears as a DualSense-compatible HID device, so the app first probes candidate devices by reading the DS5Dongle-specific firmware version report.

Reference: upstream tag `v0.8.0` (`src/cmd.cpp`, `src/config.h`, `src/config.cpp`, `src/usb_descriptors.cpp`). The comparison against v0.7.2 is in `docs/UPSTREAM_DIFF.md`.

## Reports

All feature reports are 64 bytes: the report ID plus 63 data bytes.

| Report ID | Direction | Description | v0.7.2 | v0.8.0 | Used by tray |
| --- | --- | --- | --- | --- | --- |
| `0xF6` | Host to device | Command report: `buffer[0]` is the function ID (see below). | yes | yes | yes |
| `0xF7` | Device to host | Read the packed `Config_body`. | 19 bytes | 24 bytes | yes |
| `0xF8` | Device to host | Read the firmware version string. | yes | yes | yes |
| `0xF9` | Device to host | Byte 0: cached Bluetooth RSSI (int8). Byte 1: audio state flags. | yes | yes | yes |
| `0xFA` | Both | Button remap table (28 bytes, `BUTTON_REMAP_COUNT`). | no | yes | no |
| `0xFB` | Both | Shortcut slots (9 slots x 7 bytes = 63 bytes). | no | yes | no |

`0xFA` and `0xFB` are managed by the official web config page and `tools/config_tool.py`. The tray never reads or writes them, so remaps and shortcuts configured there are left untouched.

### `0xF6` function IDs

| Function | Payload | Meaning | v0.8.0 |
| --- | --- | --- | --- |
| `0x01` | `Config_body` bytes | Update the config in RAM. Firmware copies `min(len, sizeof(Config_body))` bytes, then validates and clamps every field (`config_valid()`). | yes |
| `0x02` | none | Persist config (and the button sector) to flash. | yes |
| `0x03` | none | Reconnect the USB device so descriptor changes take effect. | yes |
| `0x04` | none | Reboot into the UF2 bootloader. | **no** (custom firmware only) |
| `0x05` | `buffer[1] != 0` | Start a 5-second shortcut learning window (pauses shortcut output while the web UI captures a trigger). | yes, tray does not use it |

Firmware versions containing `-custom` are treated as supporting `0xF6 + 0x04`. This is not part of the official v0.7.2 or v0.8.0 firmware.

## Firmware version (`0xF8`)

`PICO_PROGRAM_VERSION_STRING`: release builds use the tag (for example `v0.8.0`), CI builds use a short commit SHA, and local builds use `dev`. Firmware without `0xF8` is not treated as DS5Dongle by the tray app.

## RSSI and audio state (`0xF9`)

```c
int8_t  rssi  = report[0];        // [-128, 0]
uint8_t flags = report[1];
bool valid          = flags & 0x80; // set by firmware that sends this byte; 0 otherwise
bool mic_active     = flags & 0x01; // host opened the mic AND mic_select != disabled
bool speaker_active = flags & 0x02; // host drives the speaker AND speaker_select != disabled
```

The tray shows `Audio: Mic: active/idle, Speaker: active/idle` in the menu and tooltip only when the valid bit is set.

## Battery Status (`0x01`)

Battery status is parsed from the normal controller input report:

```c
uint8_t battery = input_report[52];
uint8_t level_raw = battery & 0x0F;          // 0..10
uint8_t power_state = (battery >> 4) & 0x0F;
uint8_t percent = power_state == 0x02
    ? 100
    : min(level_raw, 10) * 10;               // 0..100, 10% steps
uint8_t flags = input_report[53];            // USB power flags are used to disambiguate 0x02
```

The app follows Sony's upstream Linux `hid-playstation` interpretation for the raw fields: the lower nibble is a 0..10 battery level and `power_state == 0x02` means full/complete regardless of the raw level. DS5DongleTray intentionally displays discharging/charging values in coarse 10% steps instead of Linux's midpoint presentation.

Overlay triggers also watch the normal input report at 100 ms intervals. The latest input report battery state is cached for faster tray updates, while firmware/config/RSSI feature reports stay on the slower management polling path.

Power state names:

- `0x00`: Discharging
- `0x01`: Charging
- `0x02`: Complete
- `0x0A`: Abnormal Voltage
- `0x0B`: Abnormal Temperature
- `0x0F`: Charging Error

## Config Body (`0xF7`)

v0.7.2 and v0.8.0 both report `config_version = 5`, but the body differs in size and in the meaning of several fields. The tray detects the layout:

1. If the `0xF8` string matches `vX.Y.Z`: below 0.8.0 is the v0.7.2 layout, anything else is v0.8.0.
2. Otherwise (`dev`, SHA builds): byte 20 (`status_gpio_pin`) non-zero means v0.8.0. v0.8.0 never reports 0 there because GPIO 0 is the UART TX pin and is rejected; a v0.7.2 reply ends at byte 18, so byte 20 is zero padding.

v0.8.0 layout (24 bytes). Ranges and reset values come from `config_valid()`:

| Offset | Field | Values (reset value) | v0.7.2 meaning |
| --- | --- | --- | --- |
| 0 | `config_version` | 5 | same |
| 1-4 | `haptics_gain` (float, LE) | 1.0..2.0 (1.0) | same |
| 5 | `speaker_volume` | 0..127 (100), unused | same |
| 6 | `headset_volume` | 0..127 (100), unused | same |
| 7 | `speaker_gain` | 0: auto, 1..7 (2) | same |
| 8 | `inactive_time` | 0 disables, 1..60 min (30) | same |
| 9 | `disable_pico_led` | 0/1 (0) | same |
| 10 | `polling_rate_mode` | 0: 250 Hz, 1: 500 Hz, 2: 1000 Hz, 3: real-time (1) | 0: 250 Hz, 1: 500 Hz, **2: real-time** |
| 11 | `audio_buffer_length` | 16..128 (48) | same |
| 12 | `controller_mode` | 0: DS5, 1: DSE, 2: Auto (2) | same |
| 13 | `enable_usb_sn` | 0/1 (0) | same |
| 14 | `enable_keyboard` | 0/1 (0): expose keyboard + consumer HID interfaces (needed for `0xFB` shortcut output) | **`ps_shortcut_enabled`** |
| 15 | `mic_select` | 0: auto, 1: built-in, 2: headphone, 3: disabled (0) | **`disable_mic`** (bool) |
| 16 | `speaker_select` | 0: auto, 1: built-in, 2: headphone, 3: disabled (0) | **`disable_speaker`** (bool) |
| 17 | `enable_wake` | 0/1 (0): wake host on PS press | same |
| 18 | `trigger_reduce` | 0: auto, 1..10 (0) | same |
| 19 | `lock_volume` | 0/1 (0): ignore game/app volume changes | — |
| 20 | `status_gpio_pin` | board-usable GPIO, `0xFF` disabled (`0xFF`) | — |
| 21 | `status_gpio_mode` | 0: high while connected, 1: 200 ms pulse on connect (0) | — |
| 22 | `packet_mode` | 0: double packet, 1: single packet (0) | — |
| 23 | `disconnect_on_dock` | 0/1 (0) | — |

On v0.7.2 the tray writes `disable_mic`/`disable_speaker` as `1` only for "Disabled" and clamps polling to 0..2. It never writes offsets 19-23 on that firmware.

### Writing config

To apply config immediately, send `0xF6` with payload byte `0x01` followed by the config body (up to 62 bytes fit after the function ID). The tray then waits 50 ms and reads `0xF7` back. That read keeps a following save in order and shows the values the firmware accepted. For example, a rejected status GPIO pin comes back as `0xFF`. To persist the config to flash, send `0xF6` with payload byte `0x02`. To reconnect USB, send `0xF6` with payload byte `0x03`.

The tray uses raw-preserving read-modify-write:

- It keeps all 63 bytes read from `0xF7` and writes them back, overwriting only the fields it knows for the detected layout.
- Offset 14 (`enable_keyboard`) is never written.
- Bytes beyond the v0.8.0 body are written back unchanged, including fields and presence markers added by later firmware (sleep on dock, touchpad mouse, lightbar, and so on).
- `lock_volume`: later firmware also accepts `2` (UAC system volume). The tray keeps a raw value of 2 or more while the setting stays on, and writes `0` or `1` only when the user turns it off or on.

### USB reconnect

The firmware reads these fields only when it builds USB descriptors, so a change needs `0xF6 + 0x03`:

| Field | Descriptor effect |
| --- | --- |
| `polling_rate_mode` | `bInterval`: 0→4, 1→2, 2 and 3→1. Switching between 2 and 3 needs no reconnect. |
| `controller_mode` | `idProduct` `0x0CE6`/`0x0DF2` and the HID report descriptor |
| `enable_usb_sn` | `iSerialNumber` |
| `enable_keyboard` | Keyboard/consumer interfaces and `bNumInterfaces` |
| `enable_wake` | `bcdUSB`, REMOTE_WAKEUP in `bmAttributes`, BOS/MS OS 2.0 descriptors |

Every other field takes effect immediately through `set_config()`.

### Keyboard-only wake standby

With `enable_wake` on, firmware enumerates as a keyboard-only device while no controller is connected (so a PS press can wake the PC). In that state the DualSense interface and `0xF8` are not present. If the last config the tray read had wake enabled, it notes this in the tooltip when the dongle is not found.
