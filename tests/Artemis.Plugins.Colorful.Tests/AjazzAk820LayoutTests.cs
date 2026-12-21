using System.Xml.Linq;
using Artemis.Plugins.Colorful.Ajazz;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class AjazzAk820LayoutTests
{
    [Fact]
    public void KeyPositions_HasExpectedShapeAndRows()
    {
        (int x, int y)[] positions = AjazzAk820Layout.KeyPositions().ToArray();

        Assert.Equal(82, positions.Length);
        Assert.Equal(15, AjazzAk820Layout.Columns);
        Assert.Equal(6, AjazzAk820Layout.Rows);
        Assert.Equal(82, positions.Distinct().Count());
        Assert.Equal([.. Enumerable.Repeat(0, 14), .. Enumerable.Repeat(1, 15), .. Enumerable.Repeat(2, 15), .. Enumerable.Repeat(3, 14), .. Enumerable.Repeat(4, 14), .. Enumerable.Repeat(5, 10)], positions.Select(p => p.y).ToArray());
        Assert.All(positions, p =>
        {
            Assert.InRange(p.x, 0, AjazzAk820Layout.Columns - 1);
            Assert.InRange(p.y, 0, AjazzAk820Layout.Rows - 1);
        });
    }

    [Fact]
    public void Generate_ProducesValidSizedLayoutWithOneUnitScale()
    {
        string xml = AjazzAk820LayoutGenerator.Generate();
        XDocument document = XDocument.Parse(xml);
        XElement root = document.Root!;

        Assert.Equal("Device", root.Name.LocalName);
        Assert.Equal("AJAZZ AK820 Pro", root.Element("Name")!.Value);
        Assert.Equal("Keyboard", root.Element("Type")!.Value);
        Assert.Equal("AJAZZ", root.Element("Vendor")!.Value);
        Assert.Equal("AK820 Pro", root.Element("Model")!.Value);
        Assert.Equal("1", root.Element("LedUnitWidth")!.Value);
        Assert.Equal("1", root.Element("LedUnitHeight")!.Value);
        Assert.Equal(AjazzAk820LayoutGenerator.TotalWidth.ToString(), root.Element("Width")!.Value);
        Assert.Equal(AjazzAk820LayoutGenerator.TotalHeight.ToString(), root.Element("Height")!.Value);

        XElement[] leds = root.Element("Leds")!.Elements("Led").ToArray();
        Assert.Equal(82, leds.Length);
        Assert.Equal("LedStripe1", leds[0].Attribute("Id")!.Value);
        Assert.Equal("LedStripe82", leds[^1].Attribute("Id")!.Value);

        Assert.Equal("10", leds[0].Element("X")!.Value);
        Assert.Equal("10", leds[0].Element("Y")!.Value);
        Assert.Equal("25", leds[0].Element("Width")!.Value);
        Assert.Equal("25", leds[0].Element("Height")!.Value);

        // Last key sits on the bottom-right edge and must stay inside the device bounds.
        int lastX = int.Parse(leds[^1].Element("X")!.Value);
        int lastY = int.Parse(leds[^1].Element("Y")!.Value);
        Assert.True(lastX + 25 <= AjazzAk820LayoutGenerator.TotalWidth);
        Assert.True(lastY + 25 <= AjazzAk820LayoutGenerator.TotalHeight);
    }

    [Fact]
    public void EnsureLayoutFile_WritesAndStableAcrossCalls()
    {
        string path = AjazzAk820LayoutGenerator.EnsureLayoutFile();
        try
        {
            Assert.True(File.Exists(path));
            Assert.EndsWith(Path.Combine("Artemis", "Colorful", "Layouts", "AJAZZ AK820 Pro.xml"), path);
            string content = File.ReadAllText(path);
            Assert.Equal(AjazzAk820LayoutGenerator.Generate(), content);

            DateTime firstWrite = File.GetLastWriteTimeUtc(path);
            Thread.Sleep(20);
            string secondPath = AjazzAk820LayoutGenerator.EnsureLayoutFile();
            Assert.Equal(path, secondPath);
            Assert.Equal(firstWrite, File.GetLastWriteTimeUtc(path));
        }
        finally
        {
            // Layout file is a normal runtime artifact; leave it in place on dev machines.
        }
    }
}
