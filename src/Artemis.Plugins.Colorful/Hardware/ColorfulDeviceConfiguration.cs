using System.Text.Json;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Hardware;

/// <summary>
/// LED and HID frame configuration for a Colorful motherboard controller.
/// The defaults match the COLORFIRE B850M-MEOW WIFI7 entry of the
/// Nollie/SignalRGB community driver (Colorful_Motherboard_Controller.js):
/// 200 LEDs of RGB data, 20 LEDs per HID packet, two 60-LED ARGB channels at
/// data offsets 0 and 60.
/// A config.json file in the plugin directory can override the values.
/// </summary>
public sealed class ColorfulDeviceConfiguration
{
    public const int LedsPerPacket = 20;

    /// <summary>Total packet length: report ID + 4 header bytes + 20 LEDs * 3 color bytes.</summary>
    public const int PacketLength = 1 + 4 + LedsPerPacket * 3;

    /// <summary>Upper bound of addressable LEDs, limited by RGB.NET's LedStripe LED IDs.</summary>
    public const int MaxLedCount = 2048;

    public string Manufacturer { get; init; } = "Colorful";

    public string Model { get; init; } = "COLORFIRE B850M-MEOW WIFI7";

    /// <summary>Total LEDs in the RGB data buffer sent to the controller.</summary>
    public int DataLedCount { get; init; } = 200;

    /// <summary>ARGB header channels, in RGB data order.</summary>
    public IReadOnlyList<ColorfulChannel> Channels { get; init; } =
    [
        new ColorfulChannel("ARGB Channel 1", 60, 0),
        new ColorfulChannel("ARGB Channel 2", 60, 60)
    ];

    /// <summary>Number of LEDs exposed to Artemis.</summary>
    public int TotalLedCount => Channels.Sum(c => c.LedCount);

    public static ColorfulDeviceConfiguration Default { get; } = new();

    /// <summary>
    /// Loads the configuration from the given JSON file, falling back to
    /// <see cref="Default"/> when the file does not exist.
    /// </summary>
    public static ColorfulDeviceConfiguration Load(string path)
    {
        if (!File.Exists(path))
            return Default;

        ColorfulConfigDto? dto = JsonSerializer.Deserialize<ColorfulConfigDto>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (dto == null)
            return Default;

        return new ColorfulDeviceConfiguration
        {
            Manufacturer = string.IsNullOrWhiteSpace(dto.Manufacturer) ? Default.Manufacturer : dto.Manufacturer,
            Model = string.IsNullOrWhiteSpace(dto.Model) ? Default.Model : dto.Model,
            DataLedCount = dto.DataLedCount ?? Default.DataLedCount,
            Channels = dto.Channels is { Count: > 0 }
                ? dto.Channels.Select(c => new ColorfulChannel(
                    string.IsNullOrWhiteSpace(c.Name) ? "ARGB Channel" : c.Name,
                    c.LedCount,
                    c.DataOffset ?? -1)).ToArray()
                : Default.Channels
        }.Sanitize();
    }

    /// <summary>
    /// Clamps the configuration to values the controller and LED ID space can handle.
    /// </summary>
    public ColorfulDeviceConfiguration Sanitize()
    {
        List<ColorfulChannel> channels = [];
        int consumed = 0;
        foreach (ColorfulChannel channel in Channels)
        {
            int ledCount = Math.Clamp(channel.LedCount, 0, MaxLedCount - consumed);
            if (ledCount == 0)
                continue;

            int dataOffset = channel.DataOffset >= 0 ? channel.DataOffset : consumed;
            channels.Add(new ColorfulChannel(channel.Name, ledCount, dataOffset));
            consumed += ledCount;
            if (consumed >= MaxLedCount)
                break;
        }

        if (channels.Count == 0)
            channels.AddRange(Default.Channels);

        int requiredDataLeds = channels.Max(c => c.DataOffset + c.LedCount);
        int dataLedCount = Math.Max(DataLedCount, requiredDataLeds);
        dataLedCount = (dataLedCount + LedsPerPacket - 1) / LedsPerPacket * LedsPerPacket;

        return new ColorfulDeviceConfiguration
        {
            Manufacturer = Manufacturer,
            Model = Model,
            DataLedCount = dataLedCount,
            Channels = channels
        };
    }

    /// <summary>
    /// Maps an Artemis/RGB.NET LED ID (contiguous from <see cref="LedId.LedStripe1"/>)
    /// to its index in the controller's RGB data buffer.
    /// </summary>
    public bool TryGetDataIndex(LedId ledId, out int dataIndex)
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

    private sealed class ColorfulConfigDto
    {
        public string? Manufacturer { get; set; }
        public string? Model { get; set; }
        public int? DataLedCount { get; set; }
        public List<ColorfulChannelDto>? Channels { get; set; }
    }

    private sealed class ColorfulChannelDto
    {
        public string? Name { get; set; }
        public int LedCount { get; set; }
        public int? DataOffset { get; set; }
    }
}

/// <summary>A single ARGB header channel.</summary>
/// <param name="Name">Display name of the channel.</param>
/// <param name="LedCount">Number of LEDs on the channel.</param>
/// <param name="DataOffset">Offset of the channel's first LED in the RGB data buffer, or -1 for automatic.</param>
public sealed record ColorfulChannel(string Name, int LedCount, int DataOffset);
