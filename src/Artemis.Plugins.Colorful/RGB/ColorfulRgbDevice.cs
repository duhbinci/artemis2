using Artemis.Plugins.Colorful.Hardware;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.RGB;

/// <summary>
/// RGB.NET device representing the Colorful motherboard controller's two ARGB
/// header channels. Channel 1 LEDs are on the first row, channel 2 on the second.
/// </summary>
internal sealed class ColorfulRgbDevice : AbstractRGBDevice<ColorfulDeviceInfo>
{
    public ColorfulRgbDevice(ColorfulDeviceInfo deviceInfo, IUpdateQueue updateQueue)
        : base(deviceInfo, updateQueue)
    {
        int ledIndex = 0;
        for (int channelIndex = 0; channelIndex < ColorfulDeviceConfiguration.Channels.Length; channelIndex++)
        {
            ColorfulChannel channel = ColorfulDeviceConfiguration.Channels[channelIndex];
            for (int i = 0; i < channel.LedCount; i++)
            {
                LedId ledId = (LedId)((int)LedId.LedStripe1 + ledIndex);
                AddLed(ledId, new Point(20 + i * 30, channelIndex * 115), new Size(6, 1));
                ledIndex++;
            }
        }
    }
}
