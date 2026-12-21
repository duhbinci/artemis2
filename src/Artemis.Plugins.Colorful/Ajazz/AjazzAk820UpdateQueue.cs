using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Aggregates the colors of all keyboard LEDs into a single color and applies it
/// to the keyboard. Writes are throttled because the keyboard stores lighting
/// changes in flash memory with limited write endurance.
/// </summary>
internal sealed class AjazzAk820UpdateQueue : UpdateQueue
{
    private static readonly TimeSpan MinimumWriteInterval = TimeSpan.FromSeconds(5);

    private readonly AjazzAk820Transport _transport;
    private long _lastWriteTick;
    private (byte r, byte g, byte b) _lastColor;

    public AjazzAk820UpdateQueue(IDeviceUpdateTrigger updateTrigger, AjazzAk820Transport transport)
        : base(updateTrigger)
    {
        _transport = transport;
    }

    protected override bool Update(ReadOnlySpan<(object key, Color color)> dataSet)
    {
        if (dataSet.IsEmpty)
            return true;

        long r = 0, g = 0, b = 0;
        foreach ((object _, Color color) in dataSet)
        {
            r += color.GetR();
            g += color.GetG();
            b += color.GetB();
        }

        (byte r, byte g, byte b) average = (
            (byte)(r / dataSet.Length),
            (byte)(g / dataSet.Length),
            (byte)(b / dataSet.Length));

        if (average == _lastColor)
            return true;

        long now = Environment.TickCount64;
        if (_lastWriteTick != 0 && now - _lastWriteTick < MinimumWriteInterval.TotalMilliseconds)
            return true; // Retried by the next update

        _transport.ApplyColor(average.r, average.g, average.b);
        _lastColor = average;
        _lastWriteTick = now;
        return true;
    }
}
