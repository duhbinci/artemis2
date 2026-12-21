using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Collects per-key colors from RGB.NET and uploads them to the keyboard.
/// Writes are throttled because the keyboard stores every colour bank in flash
/// memory with limited write endurance.
/// </summary>
internal sealed class AjazzAk820UpdateQueue : UpdateQueue
{
    private readonly AjazzAk820Transport _transport;
    private readonly TimeSpan _minimumWriteInterval;
    private readonly (byte r, byte g, byte b)[] _keyColors = new (byte, byte, byte)[AjazzAk820KeyMap.KeyCount];
    private readonly (byte r, byte g, byte b)[] _lastSent = new (byte, byte, byte)[AjazzAk820KeyMap.KeyCount];
    private long _lastWriteTick;
    private bool _hasSent;

    public AjazzAk820UpdateQueue(IDeviceUpdateTrigger updateTrigger, AjazzAk820Transport transport, TimeSpan minimumWriteInterval)
        : base(updateTrigger)
    {
        _transport = transport;
        _minimumWriteInterval = minimumWriteInterval;
    }

    protected override bool Update(ReadOnlySpan<(object key, Color color)> dataSet)
    {
        foreach ((object key, Color color) in dataSet)
        {
            if (key is not LedId ledId)
                continue;

            int index = (int)ledId - (int)LedId.LedStripe1;
            if (index < 0 || index >= AjazzAk820KeyMap.KeyCount)
                continue;

            _keyColors[index] = (color.GetR(), color.GetG(), color.GetB());
        }

        if (_hasSent && _keyColors.AsSpan().SequenceEqual(_lastSent))
            return true;

        long now = Environment.TickCount64;
        if (_lastWriteTick != 0 && now - _lastWriteTick < _minimumWriteInterval.TotalMilliseconds)
            return true; // Retried by the next update

        _transport.ApplyPerKey(_keyColors);
        _keyColors.CopyTo(_lastSent, 0);
        _lastWriteTick = now;
        _hasSent = true;
        return true;
    }
}
