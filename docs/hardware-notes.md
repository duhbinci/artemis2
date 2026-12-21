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
