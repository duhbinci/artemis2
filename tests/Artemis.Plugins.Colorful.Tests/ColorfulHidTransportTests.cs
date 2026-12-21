using Artemis.Plugins.Colorful.Hardware;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class ColorfulHidTransportTests
{
    private const int ColorsPerPacket = ColorfulDeviceConfiguration.LedsPerPacket * 3; // 60

    private static byte[] Frame(int ledCount, byte seed = 1)
    {
        byte[] data = new byte[ledCount * 3];
        for (int i = 0; i < data.Length; i++)
            data[i] = (byte)((i + seed) % 251);
        return data;
    }

    private static (ColorfulHidTransport Transport, FakeHidReportChannel Channel) Create()
    {
        FakeHidReportChannel channel = new();
        return (new ColorfulHidTransport(channel), channel);
    }

    private static void AssertPacketHeader(byte[] packet, byte index)
    {
        Assert.Equal(ColorfulDeviceConfiguration.PacketLength, packet.Length);
        Assert.Equal(0x00, packet[0]);
        Assert.Equal(0x01, packet[1]);
        Assert.Equal(0x00, packet[2]);
        Assert.Equal(0x88, packet[3]);
        Assert.Equal(index, packet[4]);
    }

    [Fact]
    public void SendFrame_FirstFrame_WritesAllPacketsAndTerminator()
    {
        (ColorfulHidTransport transport, FakeHidReportChannel channel) = Create();
        byte[] data = Frame(200);
        IColorfulFrameSink sink = transport;

        using (transport)
        {
            sink.SendFrame(data);
        }

        Assert.Equal(11, channel.Writes.Count);
        for (int packetIndex = 0; packetIndex < 10; packetIndex++)
        {
            byte[] packet = channel.Writes[packetIndex];
            AssertPacketHeader(packet, (byte)packetIndex);
            Assert.Equal(data.AsSpan(packetIndex * ColorsPerPacket, ColorsPerPacket).ToArray(), packet[5..].ToArray());
        }

        byte[] terminator = channel.Writes[10];
        AssertPacketHeader(terminator, 0xFF);
        Assert.All(terminator.Skip(5), b => Assert.Equal(0, b));
        Assert.True(channel.Disposed);
    }

    [Fact]
    public void SendFrame_UnchangedFrame_WritesNothing()
    {
        (ColorfulHidTransport transport, FakeHidReportChannel channel) = Create();
        byte[] data = Frame(200);
        using (transport)
        {
            transport.SendFrame(data);
            int initialWrites = channel.Writes.Count;
            transport.SendFrame(data);
            Assert.Equal(initialWrites, channel.Writes.Count);
        }
    }

    [Fact]
    public void SendFrame_ChangedPacket_WritesOnlyChangedPacketAndTerminator()
    {
        (ColorfulHidTransport transport, FakeHidReportChannel channel) = Create();
        byte[] data = Frame(200);
        using (transport)
        {
            transport.SendFrame(data);
            channel.Writes.Clear();

            data[2 * ColorsPerPacket + 7] ^= 0x55;
            transport.SendFrame(data);

            Assert.Equal(2, channel.Writes.Count);
            AssertPacketHeader(channel.Writes[0], 2);
            Assert.Equal(data.AsSpan(2 * ColorsPerPacket, ColorsPerPacket).ToArray(), channel.Writes[0][5..].ToArray());
            AssertPacketHeader(channel.Writes[1], 0xFF);
        }
    }

    [Fact]
    public void SendFrame_MultipleChangedPackets_WritesInOrder()
    {
        (ColorfulHidTransport transport, FakeHidReportChannel channel) = Create();
        byte[] data = Frame(200);
        using (transport)
        {
            transport.SendFrame(data);
            channel.Writes.Clear();

            data[0] ^= 0x01; // packet 0
            data[9 * ColorsPerPacket + 1] ^= 0x02; // packet 9
            transport.SendFrame(data);

            Assert.Equal(3, channel.Writes.Count);
            AssertPacketHeader(channel.Writes[0], 0);
            AssertPacketHeader(channel.Writes[1], 9);
            AssertPacketHeader(channel.Writes[2], 0xFF);
        }
    }

    [Fact]
    public void SendFrame_DifferentLength_ResetsCachedFrame()
    {
        (ColorfulHidTransport transport, FakeHidReportChannel channel) = Create();
        using (transport)
        {
            transport.SendFrame(Frame(200));
            channel.Writes.Clear();

            byte[] shorter = Frame(40, seed: 3);
            transport.SendFrame(shorter);

            Assert.Equal(3, channel.Writes.Count);
            AssertPacketHeader(channel.Writes[0], 0);
            AssertPacketHeader(channel.Writes[1], 1);
            AssertPacketHeader(channel.Writes[2], 0xFF);
            Assert.Equal(shorter.AsSpan(0, ColorsPerPacket).ToArray(), channel.Writes[0][5..].ToArray());
            Assert.Equal(shorter.AsSpan(ColorsPerPacket, ColorsPerPacket).ToArray(), channel.Writes[1][5..].ToArray());
        }
    }

    [Fact]
    public void DisposedTransport_IgnoresFramesAndDisposesOnce()
    {
        (ColorfulHidTransport transport, FakeHidReportChannel channel) = Create();
        transport.Dispose();
        transport.Dispose();

        transport.SendFrame(Frame(20));

        Assert.Empty(channel.Writes);
        Assert.True(channel.Disposed);
    }
}
