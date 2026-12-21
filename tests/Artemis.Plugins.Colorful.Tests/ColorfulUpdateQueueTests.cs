using Artemis.Plugins.Colorful.Hardware;
using Artemis.Plugins.Colorful.RGB;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class ColorfulUpdateQueueTests
{
    private static Color Rgb(byte r, byte g, byte b) => new(r, g, b);

    private static byte[] LedBytes(byte[] frame, int ledIndex) =>
        frame.AsSpan(ledIndex * 3, 3).ToArray();

    private static void AssertLed(byte[] frame, int ledIndex, byte r, byte g, byte b) =>
        Assert.Equal(new[] { r, g, b }, LedBytes(frame, ledIndex));

    [Fact]
    public void Update_MapsLedIdsIntoControllerFrame()
    {
        ImmediateUpdateTrigger trigger = new();
        FakeColorfulSink sink = new();
        ColorfulUpdateQueue queue = new(trigger, sink, ColorfulDeviceConfiguration.Default);

        LedData.SendRaw(queue,
            ((object)LedId.LedStripe1, Rgb(10, 20, 30)),
            ((object)LedId.LedStripe60, Rgb(40, 50, 60)),
            ((object)LedId.LedStripe61, Rgb(70, 80, 90)),
            ((object)LedId.LedStripe120, Rgb(100, 110, 120)),
            ((object)LedId.LedStripe121, Rgb(255, 255, 255)),
            ("ignored", Rgb(1, 2, 3)));

        Assert.Single(sink.Frames);
        byte[] frame = sink.Frames[0];
        Assert.Equal(200 * 3, frame.Length);
        AssertLed(frame, 0, 10, 20, 30);
        AssertLed(frame, 59, 40, 50, 60);
        AssertLed(frame, 60, 70, 80, 90);
        AssertLed(frame, 119, 100, 110, 120);
        Assert.Equal(0, frame[1 * 3]);
        Assert.Equal(0, frame[130 * 3]);

        queue.Dispose();
    }

    [Fact]
    public void Update_SecondUpdateKeepsPreviousLedsAndSendsWholeFrame()
    {
        ImmediateUpdateTrigger trigger = new();
        FakeColorfulSink sink = new();
        ColorfulUpdateQueue queue = new(trigger, sink, ColorfulDeviceConfiguration.Default);

        LedData.Send(queue, (LedId.LedStripe1, Rgb(1, 2, 3)));
        LedData.Send(queue, (LedId.LedStripe2, Rgb(4, 5, 6)));

        Assert.Equal(2, sink.Frames.Count);
        AssertLed(sink.Frames[1], 0, 1, 2, 3);
        AssertLed(sink.Frames[1], 1, 4, 5, 6);
        queue.Dispose();
    }

    [Fact]
    public void Update_UsesConfiguredChannelOffsets()
    {
        ColorfulDeviceConfiguration config = new ColorfulDeviceConfiguration
        {
            DataLedCount = 20,
            Channels =
            [
                new ColorfulChannel("A", 2, 5),
                new ColorfulChannel("B", 3, 12)
            ]
        };
        ImmediateUpdateTrigger trigger = new();
        FakeColorfulSink sink = new();
        ColorfulUpdateQueue queue = new(trigger, sink, config);

        LedData.Send(queue,
            (LedId.LedStripe1, Rgb(1, 1, 1)),
            (LedId.LedStripe2, Rgb(2, 2, 2)),
            (LedId.LedStripe3, Rgb(3, 3, 3)),
            (LedId.LedStripe5, Rgb(5, 5, 5)));

        byte[] frame = Assert.Single(sink.Frames);
        Assert.Equal(60, frame.Length);
        AssertLed(frame, 5, 1, 1, 1);
        AssertLed(frame, 6, 2, 2, 2);
        AssertLed(frame, 12, 3, 3, 3);
        AssertLed(frame, 14, 5, 5, 5);
        Assert.Equal(0, frame[0]);
        queue.Dispose();
    }
}
