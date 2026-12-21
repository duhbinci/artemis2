using Artemis.Plugins.Colorful.Hardware;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.RGB;

/// <summary>
/// RGB.NET device representing the Colorful motherboard controller's ARGB
/// header channels. Each channel is rendered on its own row.
/// </summary>
internal sealed class ColorfulRgbDevice : AbstractRGBDevice<ColorfulDeviceInfo>
{
    public ColorfulRgbDevice(ColorfulDeviceInfo deviceInfo, IUpdateQueue updateQueue)
        : base(deviceInfo, updateQueue)
    {
        ColorfulDeviceConfiguration configuration = deviceInfo.Configuration;
        int ledIndex = 0;
        for (int channelIndex = 0; channelIndex < configuration.Channels.Count; channelIndex++)
        {
            ColorfulChannel channel = configuration.Channels[channelIndex];
            for (int i = 0; i < channel.LedCount; i++)
            {
                LedId ledId = (LedId)((int)LedId.LedStripe1 + ledIndex);
                AddLed(ledId, new Point(20 + i * 30, channelIndex * 115), new Size(6, 1));
                ledIndex++;
            }
        }
    }
}
