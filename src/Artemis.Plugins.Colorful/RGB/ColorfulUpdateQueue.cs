using Artemis.Plugins.Colorful.Hardware;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.RGB;

/// <summary>
/// Receives per-LED colors from RGB.NET, maps them into the controller's RGB
/// data buffer and sends a complete frame over HID.
/// </summary>
internal sealed class ColorfulUpdateQueue : UpdateQueue
{
    private readonly ColorfulHidTransport _transport;
    private readonly ColorfulDeviceConfiguration _configuration;
    private readonly byte[] _rgbData;

    public ColorfulUpdateQueue(IDeviceUpdateTrigger updateTrigger, ColorfulHidTransport transport, ColorfulDeviceConfiguration configuration)
        : base(updateTrigger)
    {
        _transport = transport;
        _configuration = configuration;
        _rgbData = new byte[configuration.DataLedCount * 3];
    }

    protected override bool Update(ReadOnlySpan<(object key, Color color)> dataSet)
    {
        foreach ((object key, Color color) in dataSet)
        {
            if (key is not LedId ledId || !_configuration.TryGetDataIndex(ledId, out int dataIndex))
                continue;

            int offset = dataIndex * 3;
            _rgbData[offset] = color.GetR();
            _rgbData[offset + 1] = color.GetG();
            _rgbData[offset + 2] = color.GetB();
        }

        _transport.SendFrame(_rgbData);
        return true;
    }
}
