using System.Globalization;
using System.Text;
using Artemis.Plugins.Colorful.Hardware;

namespace Artemis.Plugins.Colorful.RGB;

/// <summary>
/// Generates the RGB.NET device layout XML that matches a
/// <see cref="ColorfulDeviceConfiguration"/>, so the Artemis layout always
/// matches the configured channel and LED counts.
/// </summary>
public static class ColorfulLayoutGenerator
{
    /// <summary>
    /// Writes the layout for the given configuration to a per-user layout file
    /// and returns its path.
    /// </summary>
    public static string EnsureLayoutFile(ColorfulDeviceConfiguration configuration)
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Artemis", "Colorful", "Layouts");
        Directory.CreateDirectory(directory);

        string fileName = SanitizeFileName(configuration.Model) + ".xml";
        string path = Path.Combine(directory, fileName);
        string content = Generate(configuration);
        if (!File.Exists(path) || File.ReadAllText(path) != content)
            File.WriteAllText(path, content);

        return path;
    }

    /// <summary>
    /// Builds the layout XML for the given configuration.
    /// </summary>
    public static string Generate(ColorfulDeviceConfiguration configuration)
    {
        int maxChannelLeds = configuration.Channels.Max(c => c.LedCount);
        float width = 20 + (maxChannelLeds - 1) * 30 + 6;
        float height = configuration.Channels.Count * 115;

        StringBuilder sb = new();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        sb.AppendLine("<Device xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\">");
        sb.AppendLine($"  <Name>{Escape(configuration.Model)}</Name>");
        sb.AppendLine($"  <Description>{Escape(configuration.Manufacturer)} motherboard ARGB headers</Description>");
        sb.AppendLine("  <Author>duhbinci</Author>");
        sb.AppendLine("  <Type>Mainboard</Type>");
        sb.AppendLine($"  <Vendor>{Escape(configuration.Manufacturer)}</Vendor>");
        sb.AppendLine($"  <Model>{Escape(configuration.Model)}</Model>");
        sb.AppendLine($"  <Width>{Format(width)}</Width>");
        sb.AppendLine($"  <Height>{Format(height)}</Height>");
        sb.AppendLine("  <LedUnitWidth>30</LedUnitWidth>");
        sb.AppendLine("  <LedUnitHeight>115</LedUnitHeight>");
        sb.AppendLine("  <Leds>");

        int ledIndex = 0;
        for (int channelIndex = 0; channelIndex < configuration.Channels.Count; channelIndex++)
        {
            ColorfulChannel channel = configuration.Channels[channelIndex];
            for (int i = 0; i < channel.LedCount; i++)
            {
                ledIndex++;
                sb.AppendLine($"    <Led Id=\"LedStripe{ledIndex}\">");
                sb.AppendLine($"      <X>{20 + i * 30}</X>");
                sb.AppendLine($"      <Y>{channelIndex * 115}</Y>");
                sb.AppendLine("      <Width>6</Width>");
                sb.AppendLine("      <Height>1</Height>");
                sb.AppendLine("    </Led>");
            }
        }

        sb.AppendLine("  </Leds>");
        sb.AppendLine("</Device>");
        return sb.ToString();
    }

    private static string Format(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Escape(string value) => System.Security.SecurityElement.Escape(value) ?? value;

    private static string SanitizeFileName(string name) =>
        Path.GetInvalidFileNameChars().Aggregate(name, (current, c) => current.Replace(c, '-'));
}
