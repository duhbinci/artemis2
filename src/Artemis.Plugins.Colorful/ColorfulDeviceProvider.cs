using Artemis.Core;
using Artemis.Core.DeviceProviders;
using Artemis.Core.Services;
using Artemis.Plugins.Colorful.RGB;
using RGB.NET.Core;
using Serilog;

namespace Artemis.Plugins.Colorful;

/// <summary>
/// Artemis device provider for the Colorful motherboard lighting controller.
/// Talks to the controller directly over HID; no SignalRGB or OpenRGB software
/// is required.
/// </summary>
[PluginFeature(Name = "Colorful Motherboard Device Provider")]
public sealed class ColorfulDeviceProvider : DeviceProvider
{
    private readonly ILogger _logger;
    private readonly IDeviceService _deviceService;
    private ColorfulRgbDeviceProvider? _rgbDeviceProvider;

    public ColorfulDeviceProvider(ILogger logger, IDeviceService deviceService)
    {
        _logger = logger;
        _deviceService = deviceService;
    }

    public override IRGBDeviceProvider RgbDeviceProvider => _rgbDeviceProvider ??= new ColorfulRgbDeviceProvider();

    public override void Enable()
    {
        RgbDeviceProvider.Exception += OnRgbDeviceProviderException;
        _deviceService.AddDeviceProvider(this);
    }

    public override void Disable()
    {
        _deviceService.RemoveDeviceProvider(this);
        RgbDeviceProvider.Exception -= OnRgbDeviceProviderException;
        _rgbDeviceProvider?.Dispose();
        _rgbDeviceProvider = null;
    }

    private void OnRgbDeviceProviderException(object? sender, ExceptionEventArgs e) =>
        _logger.Debug(e.Exception, "Colorful RGB device provider exception: {Message}", e.Exception.Message);
}
