using System.Globalization;
using System.Text;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Generates the RGB.NET device layout XML for the AK820 Pro.
/// </summary>
public static class AjazzAk820LayoutGenerator
{
    public static string EnsureLayoutFile()
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Artemis", "Colorful", "Layouts");
        Directory.CreateDirectory(directory);

        string path = Path.Combine(directory, "AJAZZ AK820 Pro.xml");
        string content = Generate();
        if (!File.Exists(path) || File.ReadAllText(path) != content)
            File.WriteAllText(path, content);

        return path;
    }

    public static string Generate()
    {
        StringBuilder sb = new();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        sb.AppendLine("<Device xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\">");
        sb.AppendLine("  <Name>AJAZZ AK820 Pro</Name>");
        sb.AppendLine("  <Description>AJAZZ AK820 Pro keyboard</Description>");
        sb.AppendLine("  <Author>duhbinci</Author>");
        sb.AppendLine("  <Type>Keyboard</Type>");
        sb.AppendLine("  <Vendor>AJAZZ</Vendor>");
        sb.AppendLine("  <Model>AK820 Pro</Model>");
        sb.AppendLine($"  <Width>{Format(AjazzAk820Layout.Columns * 30)}</Width>");
        sb.AppendLine($"  <Height>{Format(AjazzAk820Layout.Rows * 30)}</Height>");
        sb.AppendLine("  <LedUnitWidth>30</LedUnitWidth>");
        sb.AppendLine("  <LedUnitHeight>30</LedUnitHeight>");
        sb.AppendLine("  <Leds>");

        int index = 0;
        foreach ((int x, int y) in AjazzAk820Layout.KeyPositions())
        {
            index++;
            sb.AppendLine($"    <Led Id=\"LedStripe{index}\">");
            sb.AppendLine($"      <X>{10 + x * 30}</X>");
            sb.AppendLine($"      <Y>{10 + y * 30}</Y>");
            sb.AppendLine("      <Width>25</Width>");
            sb.AppendLine("      <Height>25</Height>");
            sb.AppendLine("    </Led>");
        }

        sb.AppendLine("  </Leds>");
        sb.AppendLine("</Device>");
        return sb.ToString();
    }

    private static string Format(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
