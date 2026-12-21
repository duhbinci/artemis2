# Project TODO

This is the implementation and validation checklist for the Artemis 2 RGB
plugin. Checkboxes indicate repository work that has actually been completed;
a successful compile alone does not count as working hardware support.

## Scope

### Pass 1

- [x] Synchronize the Colorful motherboard lighting with Artemis effects.
- [x] Expose motherboard-connected 5V ARGB header lighting as controllable zones.
- [x] Synchronize the AJAZZ AK820 Pro keyboard over wired USB.
- [x] Keep updates synchronized across the motherboard and keyboard.
- [ ] Support safe disconnect/reconnect and device shutdown.

### Deferred / out of scope

- [ ] Pass 2: Kingston RAM RGB support (known to work in SignalRGB).
- [ ] Fan speed, PWM, RPM, and fan-curve control (not part of this project).

## Foundation and build

- [x] Create the Artemis plugin repository and project scaffold.
- [x] Add the Colorful controller identity (VID:PID `2F4C:1018`).
- [x] Add read-only HID discovery for matching controller interfaces.
- [x] Add hardware notes documenting known facts and unverified assumptions.
- [x] Align the direct HidSharp dependency with Artemis Core's minimum version (`2.6.4`).
- [x] Verify the GitHub Actions build succeeds after the HidSharp update (run 50748988861, and again on 50749060396).
- [ ] Resolve any remaining build, packaging, or Artemis API compatibility errors.
- [x] Implement and register a working Artemis device provider.
- [x] Verify the plugin loads and unloads cleanly in Artemis 2.

## Colorful motherboard controller

Target board: COLORFIRE B850M-MEOW WIFI7 (V14), USB VID:PID `2F4C:1018`.

- [x] Identify the motherboard model and USB controller identity.
- [x] Enumerate matching HID interfaces without sending reports.
- [x] Obtain the Nollie/SignalRGB reference file `Colorful_Motherboard_Controller.js` (public GitLab repository, fetched 2026-12-21).
- [x] Inspect the reference implementation and identify the correct HID interface (`mi_02`, usage page `0xFF01`, usage `0x0001`).
- [x] Port the documented initialization and communication sequence (65-byte packets, 20 LEDs per packet, `0xFF` terminator).
- [x] Implement RGB frame construction and writes from Artemis LED colors (native HidSharp transport, no SignalRGB/OpenRGB dependency).
- [ ] Identify onboard lighting zones and their LED counts.
- [ ] Determine the motherboard 5V ARGB header behavior and LED mapping.
- [ ] Verify disconnect, reconnect, error handling, and safe shutdown.
- [ ] Test motherboard lighting with static colors and animated Artemis effects.

## MONTECH SKY 3 case lighting

The horizon strip and case fans are expected to follow the motherboard ARGB
header only if the case hub's motherboard-sync input is connected to that
header. This wiring has not yet been confirmed.

- [ ] Confirm whether the case hub's 3-pin 5V ARGB sync lead is connected to a motherboard header or the case lighting is controlled only by the case button.
- [ ] If motherboard-connected, identify the exact header and total LED count.
- [ ] Verify the horizon strip and hub-connected fans respond to Artemis effects.
- [ ] Document the final zone name, LED count, and physical mapping.

## AJAZZ AK820 Pro keyboard

Keep the keyboard transport separate from the motherboard controller. Do not
send guessed HID reports; verify the exact hardware revision and protocol first.

- [ ] Confirm the exact AK820 Pro hardware revision and wired USB mode.
- [x] Capture the keyboard's USB VID:PID and HID interface details on Windows (C45:8009, control on FF13:0001, report ID 0).
- [x] Inspect community driver implementations and any available SignalRGB driver.
- [x] Verify protocol behavior and licensing before porting code (static color confirmed on hardware).
- [x] Identify the lighting HID interface and report format.
- [x] Implement keyboard initialization and RGB frame updates (global mode, per-key colour bank and RAM-only live streaming, verified on hardware).
- [x] Map physical keys to Artemis LEDs (82-key ANSI layout).
- [ ] Handle USB disconnect/reconnect and safe shutdown.
- [ ] Test static colors, per-key output, and synchronized Artemis effects.

## Artemis integration and effects

- [ ] Confirm the supported Artemis device-provider and RGB device APIs for the current SDK.
- [x] Expose the motherboard and keyboard as discoverable Artemis devices.
- [ ] Define stable LED layouts and mappings for each device.
- [x] Map Artemis effect output to both device transports.
- [x] Keep update timing coordinated without blocking Artemis's update loop.
- [ ] Handle device removal, reconnect, and provider disable/enable.
- [ ] Verify cleanup releases HID handles and restores a safe lighting state.

## Packaging, installation, and validation

- [x] Produce a successful Windows x64 Release build (local and GitHub Actions).
- [x] Generate the Artemis-installable plugin package.
- [x] Install the package into Artemis 2 and verify it appears/enables correctly.
- [ ] Document where to install the plugin and how to locate the devices in Artemis.
- [ ] Document a simple first-color test for each device.
- [ ] Validate motherboard zones and the MONTECH case lighting.
- [ ] Validate wired keyboard RGB control.
- [ ] Validate synchronized effects across motherboard lighting and keyboard.
- [ ] Publish a GitHub release with the package and test instructions.

## Inputs needed to unblock hardware work

- [x] Provide `Colorful_Motherboard_Controller.js` from the Nollie/SignalRGB driver project.
- [ ] Confirm the MONTECH SKY 3 hub's motherboard-sync wiring versus case-button-only control.
- [ ] Provide the keyboard's Windows USB hardware IDs and confirm the exact AK820 Pro revision / wired connection.

## Current milestone

The Colorful motherboard device provider is working in Artemis: the controller
is detected over HID, effects render to the ARGB headers, and the Ambilight
profile drives the lighting from the screen. The AJAZZ AK820 Pro keyboard
provider streams per-key frames through the RAM-only 0x20 live path on a
background worker with a 1 s heartbeat (no repeated flash writes), with the
legacy 0x23 flash-bank path available as a fallback. Layout generation has
been fixed so Artemis keeps all 82 keyboard LEDs and 120 motherboard LEDs.
The Ambilight profile's layer transform was corrected from an accidental
2000% x 400% zoom to 100% x 100%, and the layer was split per device so each
device samples the full screen. Unit tests enforce at least 80% line coverage
in CI. Visual verification of the synchronized keyboard effect and the
MONTECH case wiring remain.
