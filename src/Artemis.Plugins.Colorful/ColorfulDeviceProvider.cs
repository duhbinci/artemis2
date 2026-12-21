using Artemis.Core;
using Artemis.Core.DeviceProviders;
using Artemis.Core.Services;
using Artemis.Plugins.Colorful.Hardware;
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
    private readonly Plugin _plugin;
    private ColorfulDeviceConfiguration _configuration = ColorfulDeviceConfiguration.Default;
    private ColorfulRgbDeviceProvider? _rgbDeviceProvider;

    public ColorfulDeviceProvider(ILogger logger, IDeviceService deviceService, Plugin plugin)
    {
        _logger = logger;
        _deviceService = deviceService;
        _plugin = plugin;
        _logger.Information("ColorfulDeviceProvider constructed");
    }

    public override IRGBDeviceProvider RgbDeviceProvider => _rgbDeviceProvider ??= new ColorfulRgbDeviceProvider(_configuration);

    public override void Enable()
    {
        _logger.Information("ColorfulDeviceProvider enabling");
        _configuration = LoadConfiguration();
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
        new(ColorfulLayoutGenerator.EnsureLayoutFile(_configuration));

    private ColorfulDeviceConfiguration LoadConfiguration()
    {
        string path = Path.Combine(_plugin.Directory.FullName, "config.json");
        try
        {
            ColorfulDeviceConfiguration configuration = ColorfulDeviceConfiguration.Load(path);
            _logger.Information("Colorful configuration loaded: {Channels} channel(s), {Leds} LEDs, {DataLeds} data LEDs",
                configuration.Channels.Count, configuration.TotalLedCount, configuration.DataLedCount);
            return configuration;
        }
        catch (Exception e)
        {
            _logger.Warning(e, "Failed to read Colorful configuration from {Path}, using defaults", path);
            return ColorfulDeviceConfiguration.Default;
        }
    }

    private void OnRgbDeviceProviderException(object? sender, ExceptionEventArgs e) =>
        _logger.Debug(e.Exception, "Colorful RGB device provider exception: {Message}", e.Exception.Message);
}
