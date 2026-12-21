# Hardware notes

## Motherboard controller

Known target:

- Board: COLORFIRE B850M-MEOW WIFI7 (V14)
- USB VID:PID: `2F4C:1018`
- USB topology: composite HID device with multiple interfaces

The first implementation milestone is read-only discovery of matching HID
interfaces. It records the device path and report lengths without opening a
stream or writing to the device.

Do not infer the active interface or report protocol from VID/PID alone.
Those details must be ported from the Colorful SignalRGB reference driver.

## Confirmed on real hardware (2026-12-21)

Enumerated on the target machine:

| Interface | Usage page:usage | Max in/out | Notes |
| --- | --- | --- | --- |
| `mi_00` | `0001:0006` (keyboard) | 9 / 2 | Not openable by the plugin |
| `mi_01` | `FF00:0001` | 65 / 65 | Openable, not used by the reference driver |
| `mi_02` | `FF01:0001` | 65 / 65 | Openable, **lighting control interface** |

The Nollie/SignalRGB driver (`Colorful_Motherboard_Controller.js`) validates
`usage_page 0xFF01` with `usage 0x0001`, which matches `mi_02`.

## HID protocol (from the reference driver)

- Output reports are 65 bytes: `[0x00 report ID, 0x01, 0x00, 0x88, packet index, 20 LEDs x 3 color bytes]`.
- A full frame is `RGBDataLedConst` LEDs of RGB data split into packets of 20 LEDs.
- After the last packet, a terminator packet with index `0xFF` is written.
- The controller does not acknowledge frames; writes are fire-and-forget.

For the COLORFIRE B850M-MEOW WIFI7 the reference configuration is:

- 200 LEDs of RGB data (`RGBDataLedConst`), 20 LEDs per packet.
- ARGB channel 1: 60 LEDs at data offset 0.
- ARGB channel 2: 60 LEDs at data offset 60.
- No separate subdevices are mapped for this board.


## AJAZZ AK820 Pro keyboard (wired USB)

Enumerated on the target machine:

| Interface | Usage | Reports | Role |
| --- | --- | --- | --- |
| `mi_03` | `FF13:0001` | 65-byte feature/in/out, report ID 0 | control (lighting, settings) |
| `mi_02` | `FF68:0061` | 65-byte in, 4097-byte out | TFT display data |

USB identity: SONiX `0C45:8009`, product name "AK820". The 2.4 GHz dongle
(`1D57:FA60`) and Bluetooth expose separate HID stacks.

### Verified feature-report transaction

Confirmed on the target unit (static blue applied successfully):

- Every feature buffer is report ID `0x00` followed by 64 payload bytes.
- Payloads begin `04 <command> <subcommand>`, with a little-endian value at
  payload bytes 8-9.
- Wait 35 ms before each send and 50 ms before reading the feature response.
- A lighting change is: START (`18`, value 1), mode preamble (`13`, value 1),
  mode data, SAVE (`02`, value 0), END (`F0`, value 1).
- Mode data carries the mode at byte 0, RGB at 1-3, rainbow at 8,
  brightness/speed/direction at 9/10/11 and `55 AA` at 14-15.
- Static is Breath (mode 7) at speed zero.

The keyboard stores lighting changes in flash, so writes are throttled to one
every 5 seconds by the plugin. The red keys sometimes visible are the
battery/charging indicator LEDs, which are not addressable.

### Per-key colours (verified)

Per-key output uses the custom-mode colour bank, confirmed on the target unit
(all keys purple, W red):

1. Mode session: START (`18`, flag 0), lighting preamble (`13`, flag 1),
   mode-80 packet (brightness at payload byte 9, `AA 55` at 14-15),
   SAVE (`02`), END (`F0`).
2. Bank session: START, `23` with payload byte 8 = 9, nine raw 64-byte
   payloads containing the 576-byte bank, SAVE, END.

The bank stores `[light index, R, G, B]` at `light index * 4` with `AA 55` in
bytes 574-575. Light indices follow the vendor ANSI layout table. Because every
bank upload is a flash write, the plugin throttles keyboard writes to one every
300 seconds by default (`keyboardMinIntervalSeconds` in `config.json`); true
frame-rate streaming is not possible through this path.

### Vendor-driver live per-key path (decoded, pending hardware verification)

Static analysis of the official installer V1.0.0.5
(`DeviceDriver.exe` SHA-256
`14B6919B59B86F6BD1465E544032B41CA4F12CA35E36BD81D3AB33ACA14A605A`, extracted
from the Inno Setup package with `innoextract`) shows a second, non-flash
per-key path used by the vendor app:

- Live frame upload (`FUN_00427E10` and `FUN_004329E0`): command `04 20` with
  payload byte 8 = `8` for the wired variant, followed by eight raw 64-byte
  chunks (512 bytes), then SAVE (`02`). No START/END wrapper.
- The 512-byte frame is up to 128 entries of four bytes
  `[light index, R, G, B]`; entry 0 of `FUN_00427E10` comes from a
  key-id-to-light-index map and its RGB is scaled by a per-item brightness
  factor. `FUN_004329E0` writes the RGB bytes directly.
- Live state readback (`FUN_0042AEE0`): `04 F5` with payload byte 8 = `9`,
  ACK, then nine 64-byte response chunks. The response is indexed by
  `light index * 4` with R/G/B at offsets +1/+2/+3.
- Firmware community analysis (`ak820ctl`) shows the `0x23` handler calls the
  flash I/O helper for `0x9C00`, while the `0x20` handler only sets a state
  byte and has no flash I/O call, which is consistent with `0x20` staging a RAM
  frame. Whether the trailing SAVE (`02`) commits that RAM frame to flash still
  needs to be tested on hardware.

The wired keyboard (`0C45:8009`) must be connected by USB cable for the probe;
the 2.4 GHz dongle (`0C45:FDFD`) has a different HID interface and is out of
scope.

## MONTECH SKY 3 lighting

The case's horizon ARGB strip and case fans are expected to be controlled
through the case's ARGB hub and motherboard 5V ARGB connection, if wired that
way. In that arrangement, the plugin should expose the motherboard header as
a lighting zone; the case strip and hub-connected fans follow that header.

This is a topology assumption, not a confirmed wiring diagram for this
specific build. Keep the case lighting mapped to the actual motherboard
header and LED count once the connection and reference driver are verified.

## Explicitly out of scope for pass 1

- Fan speed, PWM, RPM, and fan curves.
- Kingston RAM lighting (planned for pass 2).
- Guessed HID initialization or frame-write reports.
