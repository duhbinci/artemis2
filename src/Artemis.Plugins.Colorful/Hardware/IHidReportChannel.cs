namespace Artemis.Plugins.Colorful.Hardware;

/// <summary>
/// Writes HID output reports to the Colorful lighting controller.
/// The production implementation wraps HidSharp's <c>HidStream</c>; tests use
/// an in-memory fake.
/// </summary>
internal interface IHidReportChannel : IDisposable
{
    void Write(byte[] buffer);
}

/// <summary>
/// Sink for complete motherboard RGB data frames (200 LEDs by default).
/// </summary>
internal interface IColorfulFrameSink
{
    void SendFrame(ReadOnlySpan<byte> rgbData);
}
