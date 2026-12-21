using HidSharp;
using HidSharp.Reports;

namespace Artemis.Plugins.Colorful.Hardware;

/// <summary>
/// Direct HID transport to the Colorful motherboard lighting controller.
/// No SignalRGB or OpenRGB software is involved: the packet format follows the
/// protocol documented in the community driver Colorful_Motherboard_Controller.js.
/// </summary>
public sealed class ColorfulHidTransport : IDisposable, IColorfulFrameSink
{
    private readonly IHidReportChannel _stream;
    private readonly object _writeLock = new();
    private readonly byte[] _packet = new byte[ColorfulDeviceConfiguration.PacketLength];
    private byte[]? _lastSentColors;
    private bool _disposed;

    internal ColorfulHidTransport(IHidReportChannel stream)
    {
        _stream = stream;
    }

    /// <summary>
    /// Opens the vendor lighting interface (usage page 0xFF01, usage 0x0001)
    /// of the first matching Colorful controller, or returns <c>null</c> when
    /// no controller is present.
    /// </summary>
    public static ColorfulHidTransport? TryOpen()
    {
        foreach (HidDevice device in DeviceList.Local.GetHidDevices(
                     ColorfulControllerIdentity.VendorId,
                     ColorfulControllerIdentity.ProductId))
        {
            if (!HasLightingInterface(device))
                continue;
            if (!device.TryOpen(out HidStream stream))
                continue;

            return new ColorfulHidTransport(new HidStreamReportChannel(stream));
        }

        return null;
    }

    private sealed class HidStreamReportChannel : IHidReportChannel
    {
        private readonly HidStream _stream;

        public HidStreamReportChannel(HidStream stream)
        {
            _stream = stream;
            _stream.WriteTimeout = 1000;
        }

        public void Write(byte[] buffer) => _stream.Write(buffer);

        public void Dispose() => _stream.Dispose();
    }

    private static bool HasLightingInterface(HidDevice device)
    {
        try
        {
            ReportDescriptor descriptor = device.GetReportDescriptor();
            return descriptor.DeviceItems.Any(item => item.Usages.GetAllValues().Any(usage =>
                (usage >> 16) == ColorfulControllerIdentity.UsagePage &&
                (usage & 0xFFFF) == ColorfulControllerIdentity.Usage));
        }
        catch
        {
            // Interfaces without a readable descriptor are not the lighting interface.
            return false;
        }
    }

    /// <summary>
    /// Sends a full RGB frame. The controller expects fixed 65-byte packets of
    /// 20 LEDs each, terminated by a packet with index 0xFF. Packets whose
    /// colors did not change since the last frame are skipped to reduce USB
    /// traffic and latency; the controller keeps the previous values.
    /// </summary>
    public void SendFrame(ReadOnlySpan<byte> rgbData)
    {
        if (_disposed)
            return;

        int packetCount = rgbData.Length / 3 / ColorfulDeviceConfiguration.LedsPerPacket;
        int packetColorBytes = ColorfulDeviceConfiguration.LedsPerPacket * 3;
        lock (_writeLock)
        {
            if (_lastSentColors == null || _lastSentColors.Length != rgbData.Length)
            {
                _lastSentColors = new byte[rgbData.Length];
                rgbData.CopyTo(_lastSentColors);
                for (int packetIndex = 0; packetIndex < packetCount; packetIndex++)
                    WritePacket((byte)packetIndex, rgbData.Slice(packetIndex * packetColorBytes, packetColorBytes));
                WritePacket(0xFF, ReadOnlySpan<byte>.Empty);
                return;
            }

            bool anyChanged = false;
            for (int packetIndex = 0; packetIndex < packetCount; packetIndex++)
            {
                int offset = packetIndex * packetColorBytes;
                ReadOnlySpan<byte> colors = rgbData.Slice(offset, packetColorBytes);
                if (colors.SequenceEqual(_lastSentColors.AsSpan(offset, packetColorBytes)))
                    continue;

                colors.CopyTo(_lastSentColors.AsSpan(offset, packetColorBytes));
                WritePacket((byte)packetIndex, colors);
                anyChanged = true;
            }

            if (anyChanged)
                WritePacket(0xFF, ReadOnlySpan<byte>.Empty);
        }
    }

    private void WritePacket(byte index, ReadOnlySpan<byte> colors)
    {
        Span<byte> packet = _packet;
        packet.Clear();
        packet[0] = 0x00; // HID report ID
        packet[1] = 0x01;
        packet[2] = 0x00;
        packet[3] = 0x88;
        packet[4] = index;
        colors.CopyTo(packet[5..]);
        _stream.Write(_packet);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _stream.Dispose();
    }
}
