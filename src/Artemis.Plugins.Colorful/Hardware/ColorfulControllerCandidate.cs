namespace Artemis.Plugins.Colorful.Hardware;

/// <summary>
/// Read-only information about a matching HID interface.
/// This type intentionally contains no handle capable of sending reports.
/// </summary>
public sealed record ColorfulControllerCandidate(
    string DevicePath,
    string? Manufacturer,
    string? ProductName,
    int InputReportLength,
    int OutputReportLength);
