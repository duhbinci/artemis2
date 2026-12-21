using System.Xml.Linq;
using Artemis.Core;
using Artemis.Plugins.Colorful.Ajazz;
using Artemis.Plugins.Colorful.Hardware;
using Artemis.Plugins.Colorful.RGB;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class LayoutGeneratorAndApplyTests
{
    [Fact]
    public void ColorfulLayout_DefaultConfig_HasExpectedXml()
    {
        string xml = ColorfulLayoutGenerator.Generate(ColorfulDeviceConfiguration.Default);
        XElement root = XDocument.Parse(xml).Root!;

        Assert.Equal("Device", root.Name.LocalName);
        Assert.Equal("COLORFIRE B850M-MEOW WIFI7", root.Element("Name")!.Value);
        Assert.Equal("Colorful motherboard ARGB headers", root.Element("Description")!.Value);
        Assert.Equal("duhbinci", root.Element("Author")!.Value);
        Assert.Equal("Mainboard", root.Element("Type")!.Value);
        Assert.Equal("Colorful", root.Element("Vendor")!.Value);
        Assert.Equal("COLORFIRE B850M-MEOW WIFI7", root.Element("Model")!.Value);
        Assert.Equal("1796", root.Element("Width")!.Value);
        Assert.Equal("230", root.Element("Height")!.Value);
        Assert.Equal("1", root.Element("LedUnitWidth")!.Value);
        Assert.Equal("1", root.Element("LedUnitHeight")!.Value);

        XElement[] leds = root.Element("Leds")!.Elements("Led").ToArray();
        Assert.Equal(120, leds.Length);
        Assert.Equal("LedStripe1", leds[0].Attribute("Id")!.Value);
        Assert.Equal("20", leds[0].Element("X")!.Value);
        Assert.Equal("0", leds[0].Element("Y")!.Value);
        Assert.Equal("6", leds[0].Element("Width")!.Value);
        Assert.Equal("1", leds[0].Element("Height")!.Value);

        Assert.Equal("1790", leds[59].Element("X")!.Value);
        Assert.Equal("0", leds[59].Element("Y")!.Value);
        Assert.Equal("20", leds[60].Element("X")!.Value);
        Assert.Equal("115", leds[60].Element("Y")!.Value);
        Assert.Equal("1790", leds[119].Element("X")!.Value);
        Assert.Equal("115", leds[119].Element("Y")!.Value);
    }

    [Fact]
    public void ColorfulLayout_CustomConfig_EscapesNamesAndComputesDimensions()
    {
        ColorfulDeviceConfiguration config = new()
        {
            Manufacturer = "A&B <Vendor>",
            Model = "M<1>",
            DataLedCount = 20,
            Channels = [new ColorfulChannel("Top", 2, 0)]
        };

        string xml = ColorfulLayoutGenerator.Generate(config);
        XElement root = XDocument.Parse(xml).Root!;

        Assert.Equal("M<1>", root.Element("Name")!.Value);
        Assert.Equal("A&B <Vendor> motherboard ARGB headers", root.Element("Description")!.Value);
        Assert.Equal("A&B <Vendor>", root.Element("Vendor")!.Value);
        Assert.Equal("M<1>", root.Element("Model")!.Value);
        Assert.Equal("56", root.Element("Width")!.Value); // 20 + (2-1)*30 + 6
        Assert.Equal("115", root.Element("Height")!.Value);
        Assert.Equal(2, root.Element("Leds")!.Elements("Led").Count());
    }

    [Fact]
    public void ColorfulLayout_EnsureLayoutFile_WritesSanitizedFile()
    {
        ColorfulDeviceConfiguration config = new()
        {
            Model = "Test:Model<>?",
            Channels = [new ColorfulChannel("Only", 3, 0)]
        };
        string path = ColorfulLayoutGenerator.EnsureLayoutFile(config);
        try
        {
            Assert.True(File.Exists(path));
            Assert.StartsWith(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Artemis", "Colorful", "Layouts"), path);
            Assert.EndsWith("Test-Model---.xml", path);
            Assert.Equal(ColorfulLayoutGenerator.Generate(config), File.ReadAllText(path));

            DateTime firstWrite = File.GetLastWriteTimeUtc(path);
            Thread.Sleep(20);
            Assert.Equal(path, ColorfulLayoutGenerator.EnsureLayoutFile(config));
            Assert.Equal(firstWrite, File.GetLastWriteTimeUtc(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void AjazzLayout_AppliesToDeviceWithoutDroppingLeds()
    {
        string path = AjazzAk820LayoutGenerator.EnsureLayoutFile();
        ArtemisLayout layout = new(path);
        Assert.True(layout.IsValid);
        Assert.Equal(82, layout.RgbLayout.Leds.Count());

        DummyDevice device = new(RGBDeviceType.Keyboard);
        for (int i = 0; i < 82; i++)
            device.Add((LedId)((int)LedId.LedStripe1 + i));

        layout.ApplyToDevice(device, createMissingLeds: true, removeExcessiveLeds: true);

        Assert.Equal(82, device.Count);
        Led first = device.Get(LedId.LedStripe1);
        Assert.Equal(10f, first.Location.X);
        Assert.Equal(10f, first.Location.Y);
        Assert.Equal(25f, first.Size.Width);
        Assert.Equal(25f, first.Size.Height);

        Led last = device.Get(LedId.LedStripe82);
        Assert.Equal(430f, last.Location.X);
        Assert.Equal(160f, last.Location.Y);
        Assert.Equal(25f, last.Size.Width);
    }

    [Fact]
    public void ColorfulLayout_AppliesToDeviceWithExpectedGeometry()
    {
        string path = ColorfulLayoutGenerator.EnsureLayoutFile(ColorfulDeviceConfiguration.Default);
        ArtemisLayout layout = new(path);
        Assert.True(layout.IsValid);

        DummyDevice device = new(RGBDeviceType.Mainboard);
        for (int i = 0; i < 120; i++)
            device.Add((LedId)((int)LedId.LedStripe1 + i));

        layout.ApplyToDevice(device, createMissingLeds: true, removeExcessiveLeds: true);

        Assert.Equal(120, device.Count);
        Led first = device.Get(LedId.LedStripe1);
        Assert.Equal(20f, first.Location.X);
        Assert.Equal(0f, first.Location.Y);
        Assert.Equal(6f, first.Size.Width);
        Assert.Equal(1f, first.Size.Height);

        Led last = device.Get(LedId.LedStripe120);
        Assert.Equal(1790f, last.Location.X);
        Assert.Equal(115f, last.Location.Y);
        Assert.Equal(6f, last.Size.Width);
    }

    private sealed class DummyDevice : AbstractRGBDevice<DummyDeviceInfo>
    {
        private static readonly ImmediateUpdateTrigger Trigger = new();

        public DummyDevice(RGBDeviceType type)
            : base(new DummyDeviceInfo(type), new NoopUpdateQueue(Trigger))
        {
        }

        public int Count => LedMapping.Count;

        public void Add(LedId ledId) => AddLed(ledId, new Point(0, 0), new Size(1, 1));

        public Led Get(LedId ledId) => LedMapping[ledId];
    }

    private sealed class DummyDeviceInfo : IRGBDeviceInfo
    {
        public DummyDeviceInfo(RGBDeviceType type) => DeviceType = type;
        public RGBDeviceType DeviceType { get; }
        public string DeviceName => "Dummy";
        public string Manufacturer => "Test";
        public string Model => "Dummy";
        public object? LayoutMetadata { get; set; }
    }
}
