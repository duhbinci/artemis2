using Artemis.Plugins.Colorful.Hardware;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.RGB;

/// <summary>
/// RGB.NET device information for the Colorful motherboard controller.
/// </summary>
public sealed class ColorfulDeviceInfo : IRGBDeviceInfo
{
    public RGBDeviceType DeviceType => RGBDeviceType.Mainboard;
    public string DeviceName => "Colorful B850M-MEOW WIFI7 Motherboard";
    public string Manufacturer => ColorfulDeviceConfiguration.Manufacturer;
    public string Model => ColorfulDeviceConfiguration.Model;
    public object? LayoutMetadata { get; set; }
}
