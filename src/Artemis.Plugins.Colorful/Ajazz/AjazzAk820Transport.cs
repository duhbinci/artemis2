using HidSharp;
using HidSharp.Reports;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// HID transport for the AJAZZ/SONiX AK820 Pro keyboard control interface
/// (usage page 0xFF13, usage 0x0001).
/// Packet framing follows the gohv/EPOMAKER-Ajazz-AK820-Pro reference:
/// 64-byte feature reports with report ID 0x04 and a
/// START -> MODE preamble -> MODE data -> FINISH transaction.
/// Lighting writes are stored by the keyboard, so callers must throttle them.
/// </summary>
public sealed class AjazzAk820Transport : IDisposable
{
    public const int VendorId = 0x0C45;
    public const int ProductId = 0x8009;
    public const uint UsagePage = 0xFF13;
    public const uint Usage = 0x0001;

    private const byte ReportId = 0x04;
    private const int PacketLength = 64;
    private const int FeatureReportLength = 65; // report ID + 64 bytes payload

    private const byte CommandStart = 0x18;
    private const byte CommandMode = 0x13;
    private const byte CommandFinish = 0xF0;

    private const byte ModeBreath = 0x07;

    private readonly HidStream _stream;
    private readonly object _writeLock = new();
    private bool _disposed;

    private AjazzAk820Transport(HidStream stream)
    {
        _stream = stream;
        _stream.WriteTimeout = 1000;
        _stream.ReadTimeout = 500;
    }

    public static AjazzAk820Transport? TryOpen()
    {
        foreach (HidDevice device in DeviceList.Local.GetHidDevices(VendorId, ProductId))
        {
            if (!HasControlInterface(device))
                continue;
            if (!device.TryOpen(out HidStream stream))
                continue;

            return new AjazzAk820Transport(stream);
        }

        return null;
    }

    private static bool HasControlInterface(HidDevice device)
    {
        try
        {
            ReportDescriptor descriptor = device.GetReportDescriptor();
            return descriptor.DeviceItems.Any(item => item.Usages.GetAllValues().Any(usage =>
                (usage >> 16) == UsagePage && (usage & 0xFFFF) == Usage));
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Applies a solid color to the whole keyboard using the reference
    /// transaction. The keyboard persists this, so throttle calls.
    /// </summary>
    public void ApplyColor(byte r, byte g, byte b)
    {
        if (_disposed)
            return;

        lock (_writeLock)
        {
            SendFeature(ControlPacket(CommandStart, 0x00, 0x01));
            SendFeature(ControlPacket(CommandMode, 0x00, 0x01));
            SendFeature(ModeDataPacket(r, g, b));
            SendFeature(ControlPacket(CommandFinish, 0x00, 0x01));
        }
    }

    private static byte[] ControlPacket(byte command, byte byte2, byte byte8)
    {
        byte[] packet = new byte[PacketLength];
        packet[0] = ReportId;
        packet[1] = command;
        packet[2] = byte2;
        packet[8] = byte8;
        return packet;
    }

    private static byte[] ModeDataPacket(byte r, byte g, byte b)
    {
        byte[] packet = new byte[PacketLength];
        packet[0] = ModeBreath; // report ID equals the mode value in the reference
        packet[1] = r;
        packet[2] = g;
        packet[3] = b;
        packet[8] = 0;  // rainbow off
        packet[9] = 5;  // brightness (0-5)
        packet[10] = 0; // speed
        packet[11] = 0; // direction
        packet[14] = 0x55;
        packet[15] = 0xAA;
        return packet;
    }

    private void SendFeature(byte[] packet)
    {
        byte[] buffer = new byte[FeatureReportLength];
        packet.CopyTo(buffer, 0);
        _stream.SetFeature(buffer);

        // The reference implementation performs a GET_REPORT handshake after
        // every SET_REPORT; errors are non-fatal.
        try
        {
            byte[] response = new byte[FeatureReportLength];
            response[0] = packet[0];
            _stream.GetFeature(response);
        }
        catch
        {
            // Some report IDs do not support GET.
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _stream.Dispose();
    }
}
