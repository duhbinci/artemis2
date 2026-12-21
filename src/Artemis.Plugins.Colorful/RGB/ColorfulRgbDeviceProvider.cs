using Artemis.Plugins.Colorful.Hardware;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.RGB;

/// <summary>
/// RGB.NET device provider exposing the Colorful motherboard controller to Artemis.
/// </summary>
public sealed class ColorfulRgbDeviceProvider : AbstractRGBDeviceProvider
{
    private ColorfulHidTransport? _transport;

    public ColorfulRgbDeviceProvider()
        : base(30.0)
    {
    }

    protected override void InitializeSDK()
    {
        _transport = ColorfulHidTransport.TryOpen();
    }

    protected override IEnumerable<IRGBDevice> LoadDevices()
    {
        if (_transport == null)
            yield break;

        IDeviceUpdateTrigger updateTrigger = GetUpdateTrigger();
        ColorfulUpdateQueue updateQueue = new(updateTrigger, _transport);
        yield return new ColorfulRgbDevice(new ColorfulDeviceInfo(), updateQueue);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _transport?.Dispose();
        _transport = null;
    }
}
