# Protocol for `87AD:70DB` Thermalright USB LCD Screens

How the PC communicates with Thermalright "Vision" AIO liquid cooler and air cooler LCD screens powered by the ChiZhu `87AD:70DB` controller. Vitral implements this protocol cleanly from scratch based on the open reverse-engineering documentation below.

## Sources

Each detail is tagged with its verifying source(s):

| Tag | Project | License | Commit | Contribution |
|---|---|---|---|---|
| **[L]** | [Lexonight1/thermalright-trcc-linux](https://github.com/Lexonight1/thermalright-trcc-linux) | GPL-3.0 | `53b7bf1` | Decompilation of TRCC's `USBLCDNEW.exe`: `doc/PROTOCOL_USBLCDNEW.md`, `src/trcc/adapters/device/bulk_lcd.py`, `src/trcc/core/protocol.py`, `doc/REFERENCE_TECHNICAL.md`, `doc/REFERENCE_DEVICES.md` |
| **[T]** | [0iroN/trvision](https://github.com/0iroN/trvision) | MIT | `bc88670` | Windows WinUSB implementation: `protocol.py`, `usb_handler.py` |
| **[O]** | [Mistress-Lukutar/oled-webui](https://github.com/Mistress-Lukutar/oled-webui) | MIT | `b81f27a` | Protocol constants verified against USB packet captures: `src/luminaflowui/core/constants.py` |
| **[V]** | Vitral | GPL-3.0 | — | Hardware-verified on Mjolnir Vision 360 / Mjolnir Vision Pro (PM 7, SUB 2) |

## Opening the Device

- USB Vendor ID `0x87AD`, Product ID `0x70DB`, device name `USBDISPLAY` [L][T][O].
- Windows binds **WinUSB** automatically via Microsoft OS descriptors—no Zadig or third-party drivers required [T][V].
- Single vendor-specific interface (`Class 0xFF`) with two USB 2.0 High-Speed bulk endpoints (512-byte max packet size): `0x01` (**OUT**, PC → screen) and `0x81` (**IN**, screen → PC) [L][O][T][V].
- Exclusive access: only one application can hold the WinUSB handle at a time. When TRCC is open, its helper `USBLCDNEW.exe` holds the interface [T].

## Handshake

Write 64 bytes to endpoint `0x01`, then read up to 1024 bytes from endpoint `0x81` [L][T][O]:

```text
Offset  Value
0-3     12 34 56 78     magic bytes
4-55    00
56      01              device info query
57-63   00
```

Some references describe a 1024-byte reply, while the Mjolnir Vision 360 / Pro returns 64 bytes [V]; Vitral accepts any reply of 57+ bytes.

| Byte | Meaning |
|---|---|
| `0–3` | Echoed magic (`12 34 56 78`) |
| `4–11` | `SSCRM-V1` in ASCII [V] |
| `24` | `PM` (panel model ID; `0` = invalid display) |
| `36` | `SUB` (model sub-variant) |
| `48–51` | Panel unique identifier (when byte 56 is `0x81`; used by TRCC for `Theme.dc<id>`) |

Real capture example [V]:

```text
12 34 56 78 53 53 43 52 4d 2d 56 31 00 00 00 00 00 00 00 00 57 33 38 9b 07 00 00 00 20 00 00 00
06 00 00 00 02 00 00 00 00 00 00 00 01 00 00 00 xx xx xx xx 00 00 00 00 81 00 00 00 00 00 00 00
```

### Model (`PM` / `SUB`) → Resolution Table

TRCC defaults to `480 × 480` and maps specific `PM` / `SUB` combinations as follows (`src/Vitral.Core/Dispositivo/Catalogo.cs`):

| PM | SUB | Model | Resolution | Format |
|---|---|---|---|---|
| `1` | `48` / `49` | — | 1600 × 720 / 1920 × 462 | JPEG |
| `1` | other | Grand Vision | 480 × 480 | JPEG |
| `3` | — | Core Vision | 480 × 480 | JPEG |
| `4` | `1` | Hyper Vision | 480 × 480 | JPEG |
| `5` | — | Mjolnir Vision | 320 × 240 | JPEG |
| `6` | `1` / `2` | Frozen Warframe Ultra / Frozen Vision V2 | 480 × 480 (mounted 180° inverted) | JPEG |
| `7` | `1` / `2` | Stream Vision / Mjolnir Vision Pro | 640 × 480 | JPEG |
| `9, 11, 20` | — | — | 854 × 480 | JPEG |
| `10, 16` | — | — | 960 × 540 | JPEG |
| `12` | — | — | 800 × 480 | JPEG |
| `13, 17, 18` | — | — | 960 × 320 | JPEG |
| `14` | — | — | 640 × 480 | JPEG |
| `15` | — | — | 640 × 172 | RGB565 |
| `32` | — | — | 320 × 320 | RGB565 |
| `50` | — | — | 320 × 240 | RGB565 big-endian |
| `63, 64` | — | — | 1600 × 720 | JPEG |
| `65, 66` | — | — | 1920 × 462 | JPEG |
| `68` | — | — | 1280 × 480 | JPEG |
| `69` | — | — | 1920 × 440 | JPEG |
| any other | — | — | 480 × 480 | JPEG |

## Frame Packet Format

Every frame is a **64-byte header** immediately followed by the image payload [L][T][O]:

```text
Offset  Type        Value
0-3     bytes       12 34 56 78
4-7     uint32 LE   2 = JPEG, 3 = RGB565
8-11    uint32 LE   width
12-15   uint32 LE   height
16-55   —           zeros
56-59   uint32 LE   2 (frame command)
60-63   uint32 LE   image byte length
64…     bytes       image payload
```

- Standard baseline JPEG; Vitral encodes at quality 90.
- The header width and height must match the encoded JPEG dimensions; otherwise the display only draws the overlapping region silently [L].
- RGB565 panels (`PM` 15, 32, 50) expect raw uncompressed 2-bytes-per-pixel data [L] (not yet supported in Vitral).

## Transmission & Pacing

- The full packet (header + JPEG) is written to bulk endpoint `0x01` in **16 KiB** chunks [L][T].
- If the total length is an exact multiple of 512 bytes, send a **Zero-Length Packet (ZLP)** to terminate the USB bulk transfer [L][T][O].
- Always verify bytes written; a short write behaves like a disconnected screen [L].
- Frame delivery is fire-and-forget: the display sends no reply [L].
- **Watchdog timeout:** If no frame arrives for 2–3 seconds, the firmware reverts to its built-in logo [L]. Vitral re-sends the last JPEG every 1 second on static themes and streams continuously on animated themes, live clockfaces, and Screen Mirror layers.

## Brightness & Rotation

Although `USBLCDNEW.exe` defines brightness/rotation opcodes, TRCC applies dimming and rotation in software before encoding the JPEG [L], and Vitral does the same (including compensating for the 180° factory mount on `PM 6` models).

## TRCC `Theme.zt` File Format

TRCC stores pre-encoded theme animations as `Theme.zt` under `C:\TRCCCAP\Data\USBLCD\Theme<width><height>\<theme>\Theme.zt`:

```text
byte        0xDC
int32 LE    frame count (n)
int32 LE ×n cumulative frame timestamps in milliseconds
for each frame:
  int32 LE  JPEG byte length
  bytes     raw JPEG frame data
```

Each frame's display duration is its timestamp minus the previous frame's timestamp.
