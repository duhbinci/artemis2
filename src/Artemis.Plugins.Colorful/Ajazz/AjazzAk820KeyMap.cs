namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Maps the plugin's 82 keyboard LEDs (in layout order) to the firmware light
/// indices used by the AK820 Pro colour bank. Indices follow the vendor ANSI
/// layout and match the community SignalRGB driver's LED table.
/// </summary>
public static class AjazzAk820KeyMap
{
    public const int KeyCount = 82;

    /// <summary>Firmware light index for each key, in layout order.</summary>
    private static readonly int[] LightIndices =
    [
        1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 119,
        19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 103, 117,
        37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 67, 118,
        55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 85, 121,
        73, 74, 75, 76, 77, 78, 79, 80, 81, 82, 83, 84, 101, 122,
        91, 92, 93, 94, 95, 96, 98, 99, 100, 102
    ];

    /// <summary>Size of the colour bank sent to the keyboard.</summary>
    public const int BankLength = 576;

    /// <summary>Size of a live per-key frame sent via command 0x20 (8 x 64 bytes).</summary>
    public const int LiveFrameLength = 512;

    /// <summary>Number of 64-byte chunks in a live per-key frame.</summary>
    public const int LiveFrameChunkCount = LiveFrameLength / 64;

    /// <summary>
    /// Builds the 576-byte colour bank: [light index, R, G, B] per LED,
    /// with the AA 55 delimiter in the last two bytes.
    /// </summary>
    public static byte[] BuildBank(ReadOnlySpan<(byte r, byte g, byte b)> keyColors)
    {
        if (keyColors.Length != KeyCount)
            throw new ArgumentException($"Expected {KeyCount} key colors, got {keyColors.Length}.", nameof(keyColors));

        byte[] bank = new byte[BankLength];
        for (int key = 0; key < KeyCount; key++)
        {
            int lightIndex = LightIndices[key];
            int offset = lightIndex * 4;
            bank[offset] = (byte)lightIndex;
            bank[offset + 1] = keyColors[key].r;
            bank[offset + 2] = keyColors[key].g;
            bank[offset + 3] = keyColors[key].b;
        }

        bank[BankLength - 2] = 0xAA;
        bank[BankLength - 1] = 0x55;
        return bank;
    }

    /// <summary>
    /// Builds the 512-byte live per-key frame used by command 0x20: a sequential
    /// list of 4-byte entries [light index, R, G, B], zero-padded to 512 bytes.
    /// Unlike the flash colour bank, the entries are packed back-to-back.
    /// </summary>
    public static byte[] BuildLiveFrame(ReadOnlySpan<(byte r, byte g, byte b)> keyColors)
    {
        if (keyColors.Length != KeyCount)
            throw new ArgumentException($"Expected {KeyCount} key colors, got {keyColors.Length}.", nameof(keyColors));

        byte[] frame = new byte[LiveFrameLength];
        for (int key = 0; key < KeyCount; key++)
        {
            int offset = key * 4;
            frame[offset] = (byte)LightIndices[key];
            frame[offset + 1] = keyColors[key].r;
            frame[offset + 2] = keyColors[key].g;
            frame[offset + 3] = keyColors[key].b;
        }

        return frame;
    }
}
