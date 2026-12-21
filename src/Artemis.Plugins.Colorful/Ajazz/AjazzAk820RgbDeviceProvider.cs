using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// RGB.NET device provider exposing the AK820 Pro keyboard to Artemis.
/// </summary>
public sealed class AjazzAk820RgbDeviceProvider : AbstractRGBDeviceProvider
{
    private readonly AjazzAk820Options _options;
    private AjazzAk820Transport? _transport;

    public AjazzAk820RgbDeviceProvider(AjazzAk820Options options)
        : base(30.0)
    {
        _options = options;
    }

    protected override void InitializeSDK()
    {
        _transport = AjazzAk820Transport.TryOpen();
    }

    protected override IEnumerable<IRGBDevice> LoadDevices()
    {
        if (_transport == null)
            yield break;

        IDeviceUpdateTrigger updateTrigger = GetUpdateTrigger();
        AjazzAk820UpdateQueue updateQueue = new(updateTrigger, _transport, _options);
        yield return new AjazzAk820RgbDevice(new AjazzAk820DeviceInfo(), updateQueue);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _transport?.Dispose();
        _transport = null;
    }
}
