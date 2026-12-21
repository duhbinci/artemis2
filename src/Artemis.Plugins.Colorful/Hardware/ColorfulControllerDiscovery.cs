using HidSharp;

namespace Artemis.Plugins.Colorful.Hardware;

/// <summary>
/// Finds HID interfaces matching the known Colorful USB controller identity.
/// Discovery is read-only: it does not open a stream or send any HID reports.
/// </summary>
public sealed class ColorfulControllerDiscovery
{
    public IReadOnlyList<ColorfulControllerCandidate> FindCandidates()
    {
        return DeviceList.Local
            .GetHidDevices(
                ColorfulControllerIdentity.VendorId,
                ColorfulControllerIdentity.ProductId)
            .Select(device => new ColorfulControllerCandidate(
                device.DevicePath,
                device.GetManufacturer(),
                device.GetProductName(),
                device.GetMaxInputReportLength(),
                device.GetMaxOutputReportLength()))
            .ToArray();
    }
}
