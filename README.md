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

The plugin now implements a native device provider for the Colorful controller
using HidSharp over the vendor HID interface (usage page `0xFF01`, usage
`0x0001`). It does not depend on SignalRGB, OpenRGB, or any OEM RGB software at
runtime; the protocol was ported from the community SignalRGB driver
`Colorful_Motherboard_Controller.js` (Nollie).

The COLORFIRE B850M-MEOW WIFI7 is configured with two 60-LED ARGB channels and
a 200-LED RGB data frame, matching the reference driver.

## Build

Requires the .NET 10 SDK and Windows targeting packs.

```powershell
dotnet publish .\src\Artemis.Plugins.Colorful\Artemis.Plugins.Colorful.csproj -c Release
```

To build and copy the plugin into Artemis's plugin folder
(`C:\ProgramData\Artemis\Plugins`) in one step:

```powershell
dotnet build .\src\Artemis.Plugins.Colorful\Artemis.Plugins.Colorful.csproj -c Release -p:Platform=x64 -p:EnablePluginCopy=true
```

Restart Artemis afterwards. The device appears under Settings > Devices as
**Colorful B850M-MEOW WIFI7 Motherboard** once the controller is connected.

## Tests

```powershell
dotnet test .\tests\Artemis.Plugins.Colorful.Tests\Artemis.Plugins.Colorful.Tests.csproj -p:Platform=x64 `
  -p:CollectCoverage=true -p:CoverletOutputFormat=cobertura -p:Threshold=80 -p:ThresholdType=line -p:ThresholdStat=total
```

The test suite covers protocol framing for both HID transports, key-map and
layout generation, configuration parsing/sanitization, color update queues and
live-streaming behavior. CI enforces a minimum of 80% line coverage.

## Configuration

The channel/LED layout can be changed without rebuilding the plugin by placing a
`config.json` in the plugin folder (next to `plugin.json`), for example
`C:\ProgramData\Artemis\Plugins\Artemis.Plugins.Colorful-a0e28f5c\config.json`.
See `config.example.json` in this repository for the format:

- `dataLedCount`: total LEDs in the RGB data frame sent to the controller.
- `channels`: one entry per ARGB header, with `name`, `ledCount` and an optional
  `dataOffset` (defaults to the running total of previous channels).
- `keyboardLiveUpdates` (default `true`): stream AJAZZ AK820 Pro per-key colours
  through the RAM-only live frame path (no repeated flash writes). Set to
  `false` to fall back to the throttled flash-bank path.
- `keyboardLiveIntervalMs` (default `60`): minimum interval between live
  keyboard frames while colours are changing.
- `keyboardLiveHeartbeatMs` (default `1000`): how often the last live frame is
  resent while colours are static, so the keyboard keeps its live state.
- `keyboardMinIntervalSeconds` (default `300`): minimum interval between
  flash-bank writes when `keyboardLiveUpdates` is `false`.
- `keyboardBrightnessFloor` (default `0`): optional minimum brightness
  (0-255) for keyboard live frames. `0` keeps colors accurate; values like
  `12` keep dark screen content faintly visible on the keyboard.
- `keyboardGamma` (default `1`): optional gamma for keyboard live frames.
  Values below `1` (e.g. `0.7`) brighten midtones; `1` is accurate.
- `keyboardRedGain` (default `1`): optional red gain for keyboard live frames.
  The AK820 firmware scales live-frame red to about 170/255, so `1.5`
  approximately compensates it if red looks dim.

The keyboard switches to per-key custom mode once per provider session; the
remaining lighting updates are RAM-only while Artemis is running. Closing
Artemis (or power-cycling the keyboard) returns it to its last flash-persisted
colour bank.

If the keyboard appears dark while the motherboard is lit, check the active
profile's layer **Transform → Scale**: Artemis treats the value as a
percentage, so `2000 × 400` means a 20×/4× zoom that samples only the
top-left corner of the screen. Use `100 × 100` so the layer maps the full
screen, and split the layer per device if each device should reflect the whole
screen independently.

After editing the file, use **Reload** for the plugin in Artemis's Settings >
Plugins, or restart Artemis. The device layout is generated from the same
configuration, so Artemis always matches the configured LED count. Values are
clamped to the 2048 addressable LED IDs RGB.NET provides.
