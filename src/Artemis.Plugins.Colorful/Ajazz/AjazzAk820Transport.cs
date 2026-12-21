using HidSharp;
using HidSharp.Reports;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// HID transport for the AJAZZ/SONiX AK820 Pro keyboard control interface
/// (usage page 0xFF13, usage 0x0001, report ID 0).
/// The feature-report transaction follows the family-B documentation of the
/// community AK820 projects: payloads begin with 0x04, a command and a
/// subcommand, a little-endian value at payload bytes 8-9, and every lighting
/// change ends with SAVE (0x02) and END (0xF0).
/// Lighting writes are stored by the keyboard, so callers must throttle them.
/// </summary>
public sealed class AjazzAk820Transport : IDisposable
{
    public const int VendorId = 0x0C45;
    public const int ProductId = 0x8009;
    public const uint UsagePage = 0xFF13;
    public const uint Usage = 0x0001;

    private const int FeatureReportLength = 65; // report ID + 64 payload bytes
    private const int CommandDelayMs = 35;
    private const int ResponseDelayMs = 50;

    private const byte CommandSave = 0x02;
    private const byte CommandMode = 0x13;
    private const byte CommandStart = 0x18;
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
    /// Applies a solid color to the whole keyboard. The keyboard persists this,
    /// so throttle calls.
    /// </summary>
    public void ApplyColor(byte r, byte g, byte b)
    {
        if (_disposed)
            return;

        lock (_writeLock)
        {
            Send(Control(CommandStart, 0x00, 1));
            Send(Control(CommandMode, 0x00, 1));
            Send(ModeData(r, g, b));
            Send(Control(CommandSave, 0x00, 0));
            Send(Control(CommandFinish, 0x00, 1));
        }
    }

    private static byte[] Control(byte command, byte subCommand, ushort value)
    {
        byte[] buffer = new byte[FeatureReportLength];
        buffer[0] = 0x00; // report ID
        buffer[1] = 0x04;
        buffer[2] = command;
        buffer[3] = subCommand;
        buffer[9] = (byte)(value & 0xFF);
        buffer[10] = (byte)(value >> 8);
        return buffer;
    }

    private static byte[] ModeData(byte r, byte g, byte b)
    {
        byte[] buffer = new byte[FeatureReportLength];
        buffer[0] = 0x00;  // report ID
        buffer[1] = ModeBreath; // static look: breath at speed 0
        buffer[2] = r;
        buffer[3] = g;
        buffer[4] = b;
        buffer[9] = 0;  // rainbow
        buffer[10] = 5; // brightness (0-5)
        buffer[11] = 0; // speed
        buffer[12] = 0; // direction
        buffer[15] = 0x55;
        buffer[16] = 0xAA;
        return buffer;
    }

    private void Send(byte[] buffer)
    {
        Thread.Sleep(CommandDelayMs);
        _stream.SetFeature(buffer);
        Thread.Sleep(ResponseDelayMs);

        // The vendor driver reads back the feature response after every command.
        try
        {
            byte[] response = new byte[FeatureReportLength];
            stream_GetFeature(response);
        }
        catch
        {
            // Some commands do not answer; not fatal.
        }
    }

    private void stream_GetFeature(byte[] response) => _stream.GetFeature(response);

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _stream.Dispose();
    }
}
