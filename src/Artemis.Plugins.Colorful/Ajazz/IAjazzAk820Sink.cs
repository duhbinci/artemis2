namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Sink for per-key color updates on an AK820 Pro keyboard. Implemented by the
/// HID transport and replaced with a fake in unit tests.
/// </summary>
internal interface IAjazzAk820Sink
{
    /// <summary>Writes the persistent flash color bank (0x23).</summary>
    void ApplyPerKey(ReadOnlySpan<(byte r, byte g, byte b)> keyColors);

    /// <summary>Streams a RAM-only live frame (0x20).</summary>
    void ApplyLivePerKey(ReadOnlySpan<(byte r, byte g, byte b)> keyColors);
}
