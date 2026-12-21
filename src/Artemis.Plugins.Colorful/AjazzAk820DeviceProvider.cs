using Artemis.Core;
using Artemis.Core.DeviceProviders;
using Artemis.Core.Services;
using Artemis.Plugins.Colorful.Ajazz;
using RGB.NET.Core;
using Serilog;

namespace Artemis.Plugins.Colorful;

/// <summary>
/// Artemis device provider for the AJAZZ AK820 Pro keyboard over wired USB.
/// Uses the FF13 vendor control interface with throttled writes because the
/// keyboard stores lighting changes in flash memory.
/// </summary>
[PluginFeature(Name = "AJAZZ AK820 Pro Device Provider")]
public sealed class AjazzAk820DeviceProvider : DeviceProvider
{
    private readonly ILogger _logger;
    private readonly IDeviceService _deviceService;
    private AjazzAk820RgbDeviceProvider? _rgbDeviceProvider;

    public AjazzAk820DeviceProvider(ILogger logger, IDeviceService deviceService)
    {
        _logger = logger;
        _deviceService = deviceService;
    }

    public override IRGBDeviceProvider RgbDeviceProvider => _rgbDeviceProvider ??= new AjazzAk820RgbDeviceProvider();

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

    public override ArtemisLayout LoadLayout(ArtemisDevice device) =>
        new(AjazzAk820LayoutGenerator.EnsureLayoutFile());

    private void OnRgbDeviceProviderException(object? sender, ExceptionEventArgs e) =>
        _logger.Debug(e.Exception, "AK820 RGB device provider exception: {Message}", e.Exception.Message);
}
