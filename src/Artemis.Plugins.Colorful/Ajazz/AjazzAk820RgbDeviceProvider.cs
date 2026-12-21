using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// RGB.NET device provider exposing the AK820 Pro keyboard to Artemis.
/// </summary>
public sealed class AjazzAk820RgbDeviceProvider : AbstractRGBDeviceProvider
{
    private readonly TimeSpan _minimumWriteInterval;
    private AjazzAk820Transport? _transport;

    public AjazzAk820RgbDeviceProvider(TimeSpan minimumWriteInterval)
        : base(30.0)
    {
        _minimumWriteInterval = minimumWriteInterval;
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
        AjazzAk820UpdateQueue updateQueue = new(updateTrigger, _transport, _minimumWriteInterval);
        yield return new AjazzAk820RgbDevice(new AjazzAk820DeviceInfo(), updateQueue);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _transport?.Dispose();
        _transport = null;
    }
}
