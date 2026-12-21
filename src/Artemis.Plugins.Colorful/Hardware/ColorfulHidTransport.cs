using HidSharp;
using HidSharp.Reports;

namespace Artemis.Plugins.Colorful.Hardware;

/// <summary>
/// Direct HID transport to the Colorful motherboard lighting controller.
/// No SignalRGB or OpenRGB software is involved: the packet format follows the
/// protocol documented in the community driver Colorful_Motherboard_Controller.js.
/// </summary>
public sealed class ColorfulHidTransport : IDisposable
{
    private readonly HidStream _stream;
    private readonly object _writeLock = new();
    private readonly byte[] _packet = new byte[ColorfulDeviceConfiguration.PacketLength];
    private bool _disposed;

    private ColorfulHidTransport(HidStream stream)
    {
        _stream = stream;
        _stream.WriteTimeout = 1000;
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

            return new ColorfulHidTransport(stream);
        }

        return null;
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
    /// 20 LEDs each, terminated by a packet with index 0xFF.
    /// </summary>
    public void SendFrame(ReadOnlySpan<byte> rgbData)
    {
        if (_disposed)
            return;

        int packetCount = rgbData.Length / 3 / ColorfulDeviceConfiguration.LedsPerPacket;
        lock (_writeLock)
        {
            for (int packetIndex = 0; packetIndex < packetCount; packetIndex++)
            {
                ReadOnlySpan<byte> colors = rgbData.Slice(
                    packetIndex * ColorfulDeviceConfiguration.LedsPerPacket * 3,
                    ColorfulDeviceConfiguration.LedsPerPacket * 3);
                WritePacket((byte)packetIndex, colors);
            }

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
