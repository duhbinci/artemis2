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
    private readonly Plugin _plugin;
    private AjazzAk820RgbDeviceProvider? _rgbDeviceProvider;

    public AjazzAk820DeviceProvider(ILogger logger, IDeviceService deviceService, Plugin plugin)
    {
        _logger = logger;
        _deviceService = deviceService;
        _plugin = plugin;
        CanDetectPhysicalLayout = true;
        CanDetectLogicalLayout = true;
        _logger.Information("AjazzAk820DeviceProvider constructed");
    }

    public override IRGBDeviceProvider RgbDeviceProvider => _rgbDeviceProvider ??= new AjazzAk820RgbDeviceProvider(
        AjazzAk820Settings.LoadMinimumWriteInterval(Path.Combine(_plugin.Directory.FullName, "config.json")));

    public override void Enable()
    {
        _logger.Information("AjazzAk820DeviceProvider enabling");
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

    public override string GetLogicalLayout(IKeyboard keyboard) => "US";

    private void OnRgbDeviceProviderException(object? sender, ExceptionEventArgs e) =>
        _logger.Debug(e.Exception, "AK820 RGB device provider exception: {Message}", e.Exception.Message);
}
