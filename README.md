# Artemis Colorful Motherboard Plugin

Artemis 2 device-provider plugin for the Colorful controller used by the
COLORFIRE B850M-MEOW WIFI7 motherboard.

## Pass 1 scope

- Motherboard-integrated RGB lighting.
- RGB/ARGB lighting zones connected to motherboard headers and controlled by
  the motherboard's onboard controller.
- No fan speed, PWM, RPM, or fan-curve control.
- Kingston RAM lighting is intentionally deferred to pass 2.

## Hardware identification

| Property | Value |
| --- | --- |
| Motherboard | COLORFIRE B850M-MEOW WIFI7 |
| Controller USB VID:PID | `2F4C:1018` |
| USB device | Composite HID device |

The controller is exposed as a composite USB device with multiple HID
interfaces. The exact interface, report format, initialization sequence, and
LED layout must be taken from the SignalRGB Colorful driver before writing
hardware commands.

## Development status

The repository is being initialized against the official Artemis plugin
template. Hardware writes are deliberately not implemented until the
reference SignalRGB driver is available. This avoids sending guessed reports
to the motherboard controller.

Reference needed: `Colorful_Motherboard_Controller.js` from the
Nollie/SignalRGB community driver project.

## Build

Requires the .NET 10 SDK and Windows targeting packs.

```powershell
dotnet publish .\src\Artemis.Plugins.Colorful\Artemis.Plugins.Colorful.csproj -c Release
```
