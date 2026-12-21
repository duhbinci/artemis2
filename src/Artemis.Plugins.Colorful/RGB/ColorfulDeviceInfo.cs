using Artemis.Plugins.Colorful.Hardware;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.RGB;

/// <summary>
/// RGB.NET device information for the Colorful motherboard controller.
/// </summary>
public sealed class ColorfulDeviceInfo : IRGBDeviceInfo
{
    private readonly ColorfulDeviceConfiguration _configuration;

    public ColorfulDeviceInfo(ColorfulDeviceConfiguration configuration)
    {
        _configuration = configuration;
    }

    public RGBDeviceType DeviceType => RGBDeviceType.Mainboard;
    public string DeviceName => $"{_configuration.Model} Motherboard";
    public string Manufacturer => _configuration.Manufacturer;
    public string Model => _configuration.Model;
    public object? LayoutMetadata { get; set; }

    public ColorfulDeviceConfiguration Configuration => _configuration;
}
