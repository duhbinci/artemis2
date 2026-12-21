using System.Text.Json;
using Artemis.Plugins.Colorful.Hardware;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class ColorfulDeviceConfigurationTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "colorful-tests-" + Guid.NewGuid().ToString("N"));

    public ColorfulDeviceConfigurationTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        try { Directory.Delete(_directory, true); } catch { }
    }

    private string WriteConfig(string json)
    {
        string path = Path.Combine(_directory, "config.json");
        File.WriteAllText(path, json);
        return path;
    }

    [Fact]
    public void Default_HasDocumentedValues()
    {
        ColorfulDeviceConfiguration config = ColorfulDeviceConfiguration.Default;

        Assert.Equal("Colorful", config.Manufacturer);
        Assert.Equal("COLORFIRE B850M-MEOW WIFI7", config.Model);
        Assert.Equal(200, config.DataLedCount);
        Assert.Equal(120, config.TotalLedCount);
        Assert.Equal(2, config.Channels.Count);
        Assert.Equal(new ColorfulChannel("ARGB Channel 1", 60, 0), config.Channels[0]);
        Assert.Equal(new ColorfulChannel("ARGB Channel 2", 60, 60), config.Channels[1]);
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefault()
    {
        ColorfulDeviceConfiguration config = ColorfulDeviceConfiguration.Load(Path.Combine(_directory, "missing.json"));

        Assert.Same(ColorfulDeviceConfiguration.Default, config);
    }

    [Fact]
    public void Load_NullJson_ReturnsDefault()
    {
        ColorfulDeviceConfiguration config = ColorfulDeviceConfiguration.Load(WriteConfig("null"));

        Assert.Same(ColorfulDeviceConfiguration.Default, config);
    }

    [Fact]
    public void Load_CustomChannels_AutoOffsetsAndRoundsDataLedCount()
    {
        string path = WriteConfig("""
        {
          "manufacturer": "Acme",
          "model": "Board X",
          "dataLedCount": 125,
          "channels": [
            { "name": "Top", "ledCount": 10 },
            { "name": "Bottom", "ledCount": 5, "dataOffset": 20 }
          ]
        }
        """);

        ColorfulDeviceConfiguration config = ColorfulDeviceConfiguration.Load(path);

        Assert.Equal("Acme", config.Manufacturer);
        Assert.Equal("Board X", config.Model);
        Assert.Equal(140, config.DataLedCount); // rounded up to 20 LEDs per packet
        Assert.Equal(15, config.TotalLedCount);
        Assert.Equal(new ColorfulChannel("Top", 10, 0), config.Channels[0]);
        Assert.Equal(new ColorfulChannel("Bottom", 5, 20), config.Channels[1]);
    }

    [Fact]
    public void Load_EmptyOrMissingFields_FallBackToDefaults()
    {
        string path = WriteConfig("""
        {
          "manufacturer": "   ",
          "model": null,
          "channels": [
            { "name": " ", "ledCount": 3, "dataOffset": -5 }
          ]
        }
        """);

        ColorfulDeviceConfiguration config = ColorfulDeviceConfiguration.Load(path);

        Assert.Equal(ColorfulDeviceConfiguration.Default.Manufacturer, config.Manufacturer);
        Assert.Equal(ColorfulDeviceConfiguration.Default.Model, config.Model);
        Assert.Equal(200, config.DataLedCount);
        Assert.Single(config.Channels);
        Assert.Equal("ARGB Channel", config.Channels[0].Name);
        Assert.Equal(3, config.Channels[0].LedCount);
        Assert.Equal(0, config.Channels[0].DataOffset);
    }

    [Fact]
    public void Load_EmptyChannels_FallBackToDefaultChannels()
    {
        ColorfulDeviceConfiguration config = ColorfulDeviceConfiguration.Load(WriteConfig("""{ "channels": [] }"""));

        Assert.Equal(2, config.Channels.Count);
        Assert.Equal(60, config.Channels[0].LedCount);
        Assert.Equal(60, config.Channels[1].LedCount);
        Assert.Equal(120, config.TotalLedCount);
    }

    [Fact]
    public void Load_InvalidJson_Throws()
    {
        string path = WriteConfig("{ invalid");
        Assert.ThrowsAny<JsonException>(() => ColorfulDeviceConfiguration.Load(path));
    }

    [Fact]
    public void Sanitize_ClampsChannelCountsAndSkipsEmptyChannels()
    {
        ColorfulDeviceConfiguration config = new ColorfulDeviceConfiguration
        {
            Manufacturer = "Vendor",
            Model = "Model",
            DataLedCount = 10,
            Channels =
            [
                new ColorfulChannel("A", 2000, 0),
                new ColorfulChannel("B", 100, 0),
                new ColorfulChannel("C", 50, 0)
            ]
        }.Sanitize();

        Assert.Equal("Vendor", config.Manufacturer);
        Assert.Equal("Model", config.Model);
        Assert.Equal(2, config.Channels.Count);
        Assert.Equal(2000, config.Channels[0].LedCount);
        Assert.Equal(48, config.Channels[1].LedCount);
        Assert.Equal(2048, config.TotalLedCount);
        Assert.Equal(2000, config.DataLedCount); // 2000 LEDs rounded up to packet multiple
    }

    [Fact]
    public void Sanitize_ZeroOrNegativeChannelsFallBackToDefaults()
    {
        ColorfulDeviceConfiguration config = new ColorfulDeviceConfiguration
        {
            DataLedCount = 0,
            Channels =
            [
                new ColorfulChannel("Zero", 0, 0),
                new ColorfulChannel("Negative", -10, 0)
            ]
        }.Sanitize();

        Assert.Equal(2, config.Channels.Count);
        Assert.Equal(60, config.Channels[0].LedCount);
        Assert.Equal(60, config.Channels[1].LedCount);
        Assert.Equal(120, config.DataLedCount);
    }

    [Fact]
    public void Sanitize_DataLedCountCoversHighestChannelOffset()
    {
        ColorfulDeviceConfiguration config = new ColorfulDeviceConfiguration
        {
            DataLedCount = 20,
            Channels = [new ColorfulChannel("Offset", 5, 100)]
        }.Sanitize();

        Assert.Equal(120, config.DataLedCount);
        Assert.Equal(5, config.TotalLedCount);
    }

    [Fact]
    public void TryGetDataIndex_DefaultMapping()
    {
        ColorfulDeviceConfiguration config = ColorfulDeviceConfiguration.Default;

        Assert.True(config.TryGetDataIndex(LedId.LedStripe1, out int first));
        Assert.Equal(0, first);

        Assert.True(config.TryGetDataIndex(LedId.LedStripe60, out int lastChannel1));
        Assert.Equal(59, lastChannel1);

        Assert.True(config.TryGetDataIndex(LedId.LedStripe61, out int firstChannel2));
        Assert.Equal(60, firstChannel2);

        Assert.True(config.TryGetDataIndex(LedId.LedStripe120, out int lastChannel2));
        Assert.Equal(119, lastChannel2);

        Assert.False(config.TryGetDataIndex(LedId.LedStripe121, out int outOfRange));
        Assert.Equal(-1, outOfRange);

        Assert.False(config.TryGetDataIndex((LedId)0, out int invalid));
        Assert.Equal(-1, invalid);
    }

    [Fact]
    public void TryGetDataIndex_UsesCustomOffsets()
    {
        ColorfulDeviceConfiguration config = new ColorfulDeviceConfiguration
        {
            DataLedCount = 40,
            Channels =
            [
                new ColorfulChannel("A", 2, 10),
                new ColorfulChannel("B", 3, 30)
            ]
        };

        Assert.True(config.TryGetDataIndex(LedId.LedStripe1, out int a0));
        Assert.Equal(10, a0);
        Assert.True(config.TryGetDataIndex(LedId.LedStripe2, out int a1));
        Assert.Equal(11, a1);
        Assert.True(config.TryGetDataIndex(LedId.LedStripe3, out int b0));
        Assert.Equal(30, b0);
        Assert.True(config.TryGetDataIndex(LedId.LedStripe5, out int b2));
        Assert.Equal(32, b2);
        Assert.False(config.TryGetDataIndex(LedId.LedStripe6, out _));
    }
}
