using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Hardware;

/// <summary>
/// LED and HID frame configuration for the COLORFIRE B850M-MEOW WIFI7.
/// Values are taken from the "COLORFIRE B850M-MEOW WIFI7" entry of the
/// Nollie/SignalRGB community driver (Colorful_Motherboard_Controller.js):
/// 200 LEDs of RGB data, 20 LEDs per HID packet, two 60-LED ARGB channels at
/// data offsets 0 and 60.
/// </summary>
public static class ColorfulDeviceConfiguration
{
    public const string Manufacturer = "Colorful";
    public const string Model = "COLORFIRE B850M-MEOW WIFI7";

    /// <summary>Total LEDs in the RGB data buffer sent to the controller.</summary>
    public const int DataLedCount = 200;

    /// <summary>LEDs per HID packet.</summary>
    public const int LedsPerPacket = 20;

    /// <summary>Total packet length: report ID + 4 header bytes + 20 LEDs * 3 color bytes.</summary>
    public const int PacketLength = 1 + 4 + LedsPerPacket * 3;

    /// <summary>
    /// ARGB header channels of this board, in RGB data order. Each channel maps
    /// to a physical 5V three-pin ARGB header.
    /// </summary>
    public static readonly ColorfulChannel[] Channels =
    [
        new("ARGB Channel 1", 60, 0),
        new("ARGB Channel 2", 60, 60)
    ];

    /// <summary>Number of LEDs exposed to Artemis.</summary>
    public static int TotalLedCount => Channels.Sum(c => c.LedCount);

    /// <summary>
    /// Maps an Artemis/RGB.NET LED ID (contiguous from <see cref="LedId.LedStripe1"/>)
    /// to its index in the controller's RGB data buffer.
    /// </summary>
    public static bool TryGetDataIndex(LedId ledId, out int dataIndex)
    {
        int index = (int)ledId - (int)LedId.LedStripe1;
        int consumed = 0;
        foreach (ColorfulChannel channel in Channels)
        {
            if (index >= 0 && index < consumed + channel.LedCount)
            {
                dataIndex = channel.DataOffset + (index - consumed);
                return true;
            }

            consumed += channel.LedCount;
        }

        dataIndex = -1;
        return false;
    }
}

/// <summary>A single ARGB header channel.</summary>
/// <param name="Name">Display name of the channel.</param>
/// <param name="LedCount">Number of LEDs on the channel.</param>
/// <param name="DataOffset">Offset of the channel's first LED in the RGB data buffer.</param>
public sealed record ColorfulChannel(string Name, int LedCount, int DataOffset);
