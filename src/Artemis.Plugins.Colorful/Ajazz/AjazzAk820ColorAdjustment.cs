namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Optional color adjustment for AK820 live frames. All adjustments default to
/// neutral values (floor 0, gamma 1, red gain 1) so colors stay accurate.
/// </summary>
internal static class AjazzAk820ColorAdjustment
{
    public static (byte r, byte g, byte b) Apply((byte r, byte g, byte b) color, AjazzAk820Options options)
    {
        if (options.BrightnessFloor == 0 && Math.Abs(options.Gamma - 1f) < 0.0001f && Math.Abs(options.RedGain - 1f) < 0.0001f)
            return color;

        return (Channel(color.r, options.RedGain, options), Channel(color.g, 1f, options), Channel(color.b, 1f, options));
    }

    private static byte Channel(byte value, float gain, AjazzAk820Options options)
    {
        float v = Math.Clamp(value / 255f * gain, 0f, 1f);
        if (Math.Abs(options.Gamma - 1f) > 0.0001f)
            v = MathF.Pow(v, options.Gamma);
        int adjusted = Math.Max((int)MathF.Round(v * 255f), options.BrightnessFloor);
        return (byte)Math.Clamp(adjusted, 0, 255);
    }
}
