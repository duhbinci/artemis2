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
