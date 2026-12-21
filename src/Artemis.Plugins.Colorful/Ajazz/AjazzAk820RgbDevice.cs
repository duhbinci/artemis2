using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// RGB.NET device representing the AK820 Pro. The key positions mirror the
/// 82 LEDs of the keyboard as mapped by the community SignalRGB driver.
/// </summary>
internal sealed class AjazzAk820RgbDevice : AbstractRGBDevice<AjazzAk820DeviceInfo>, IKeyboard
{
    public AjazzAk820RgbDevice(AjazzAk820DeviceInfo deviceInfo, IUpdateQueue updateQueue)
        : base(deviceInfo, updateQueue)
    {
        int index = 0;
        foreach ((int x, int y) in AjazzAk820Layout.KeyPositions())
        {
            LedId ledId = (LedId)((int)LedId.LedStripe1 + index);
            AddLed(ledId, new Point(10 + x * 30, 10 + y * 30), new Size(25, 25));
            index++;
        }
    }

    IKeyboardDeviceInfo IKeyboard.DeviceInfo => DeviceInfo;
}
