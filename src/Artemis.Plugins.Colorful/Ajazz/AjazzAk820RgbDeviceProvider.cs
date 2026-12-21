using RGB.NET.Core;
using Serilog;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// RGB.NET device provider exposing the AK820 Pro keyboard to Artemis.
/// </summary>
public sealed class AjazzAk820RgbDeviceProvider : AbstractRGBDeviceProvider
{
    private readonly AjazzAk820Options _options;
    private readonly ILogger? _logger;
    private AjazzAk820Transport? _transport;

    public AjazzAk820RgbDeviceProvider(AjazzAk820Options options, ILogger? logger = null)
        : base(0.0)
    {
        _options = options;
        _logger = logger;
    }

    protected override void InitializeSDK()
    {
        _transport = AjazzAk820Transport.TryOpen();
        _logger?.Information("AK820 transport open: {Opened}", _transport != null);
    }

    protected override IEnumerable<IRGBDevice> LoadDevices()
    {
        if (_transport == null)
            yield break;

        IDeviceUpdateTrigger updateTrigger = GetUpdateTrigger();
        AjazzAk820UpdateQueue updateQueue = new(updateTrigger, _transport, _options, _logger);
        _logger?.Debug("AK820 RGB device loaded");
        yield return new AjazzAk820RgbDevice(new AjazzAk820DeviceInfo(), updateQueue);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _transport?.Dispose();
        _transport = null;
    }
}

