using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// RGB.NET device information for the AK820 Pro keyboard.
/// </summary>
public sealed class AjazzAk820DeviceInfo : IKeyboardDeviceInfo
{
    public RGBDeviceType DeviceType => RGBDeviceType.Keyboard;
    public string DeviceName => "AJAZZ AK820 Pro";
    public string Manufacturer => "AJAZZ";
    public string Model => "AK820 Pro";
    public KeyboardLayoutType Layout => KeyboardLayoutType.ANSI;
    public object? LayoutMetadata { get; set; }
}
