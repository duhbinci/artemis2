using Artemis.Plugins.Colorful.Ajazz;
using Artemis.Plugins.Colorful.Hardware;
using Artemis.Plugins.Colorful.RGB;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class DeviceTests
{
    [Fact]
    public void AjazzDeviceInfo_HasExpectedMetadata()
    {
        AjazzAk820DeviceInfo info = new();

        Assert.Equal(RGBDeviceType.Keyboard, info.DeviceType);
        Assert.Equal("AJAZZ AK820 Pro", info.DeviceName);
        Assert.Equal("AJAZZ", info.Manufacturer);
        Assert.Equal("AK820 Pro", info.Model);
        Assert.Equal(KeyboardLayoutType.ANSI, info.Layout);
        Assert.Null(info.LayoutMetadata);

        info.LayoutMetadata = "meta";
        Assert.Equal("meta", info.LayoutMetadata);
    }

    [Fact]
    public void AjazzDevice_Has82MappedLedsAndKeyboardInfo()
    {
        AjazzAk820DeviceInfo info = new();
        AjazzAk820RgbDevice device = new(info, new NoopUpdateQueue(new ImmediateUpdateTrigger()));

        Led[] leds = device.ToArray();
        Assert.Equal(82, leds.Length);
        Assert.Equal(LedId.LedStripe1, leds[0].Id);
        Assert.Equal(LedId.LedStripe82, leds[^1].Id);
        Assert.Equal(10f, leds[0].Location.X);
        Assert.Equal(10f, leds[0].Location.Y);
        Assert.Equal(25f, leds[0].Size.Width);
        Assert.Equal(25f, leds[0].Size.Height);
        Assert.Equal(430f, leds[^1].Location.X);
        Assert.Equal(160f, leds[^1].Location.Y);
        Assert.Equal(info, ((IKeyboard)device).DeviceInfo);
    }

    [Fact]
    public void ColorfulDeviceInfo_HasExpectedMetadata()
    {
        ColorfulDeviceConfiguration config = new()
        {
            Manufacturer = "V",
            Model = "M",
            DataLedCount = 20,
            Channels = [new ColorfulChannel("C", 4, 0)]
        };
        ColorfulDeviceInfo info = new(config);

        Assert.Equal(RGBDeviceType.Mainboard, info.DeviceType);
        Assert.Equal("M Motherboard", info.DeviceName);
        Assert.Equal("V", info.Manufacturer);
        Assert.Equal("M", info.Model);
        Assert.Same(config, info.Configuration);
        Assert.Null(info.LayoutMetadata);
        info.LayoutMetadata = 42;
        Assert.Equal(42, info.LayoutMetadata);
    }

    [Fact]
    public void ColorfulDevice_MapsConfiguredChannelsToRows()
    {
        ColorfulDeviceConfiguration config = new()
        {
            Manufacturer = "Colorful",
            Model = "TestBoard",
            DataLedCount = 40,
            Channels =
            [
                new ColorfulChannel("A", 3, 0),
                new ColorfulChannel("B", 2, 10)
            ]
        };
        ColorfulRgbDevice device = new(new ColorfulDeviceInfo(config), new NoopUpdateQueue(new ImmediateUpdateTrigger()));

        Led[] leds = device.ToArray();
        Assert.Equal(5, leds.Length);
        Assert.Equal(LedId.LedStripe1, leds[0].Id);
        Assert.Equal(LedId.LedStripe5, leds[^1].Id);

        Assert.Equal(20f, leds[0].Location.X);
        Assert.Equal(0f, leds[0].Location.Y);
        Assert.Equal(6f, leds[0].Size.Width);
        Assert.Equal(1f, leds[0].Size.Height);
        Assert.Equal(80f, leds[2].Location.X);
        Assert.Equal(0f, leds[2].Location.Y);

        Assert.Equal(20f, leds[3].Location.X);
        Assert.Equal(115f, leds[3].Location.Y);
        Assert.Equal(50f, leds[4].Location.X);
        Assert.Equal(115f, leds[4].Location.Y);
    }

    [Fact]
    public void Devices_UpdateWithoutSinkDoesNotThrow()
    {
        AjazzAk820RgbDevice keyboard = new(new AjazzAk820DeviceInfo(), new NoopUpdateQueue(new ImmediateUpdateTrigger()));
        ColorfulRgbDevice board = new(new ColorfulDeviceInfo(ColorfulDeviceConfiguration.Default), new NoopUpdateQueue(new ImmediateUpdateTrigger()));

        keyboard.Update();
        board.Update();
    }
}
