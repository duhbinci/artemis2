using System.Diagnostics;
using RGB.NET.Core;
using Serilog;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Collects per-key colors from RGB.NET and uploads them to the keyboard.
/// By default frames are streamed through the RAM-only live path (0x20) on a
/// background worker so Artemis updates never block on HID I/O and no flash
/// writes occur. A periodic heartbeat keeps the keyboard's live mode alive.
/// When live updates are disabled, writes fall back to the throttled flash
/// colour-bank path (0x23).
/// </summary>
internal sealed class AjazzAk820UpdateQueue : UpdateQueue
{
    private readonly IAjazzAk820Sink _transport;
    private readonly AjazzAk820Options _options;
    private readonly ILogger? _logger;
    private readonly (byte r, byte g, byte b)[] _keyColors = new (byte, byte, byte)[AjazzAk820KeyMap.KeyCount];
    private readonly (byte r, byte g, byte b)[] _lastSent = new (byte, byte, byte)[AjazzAk820KeyMap.KeyCount];
    private readonly (byte r, byte g, byte b)[] _sendBuffer = new (byte, byte, byte)[AjazzAk820KeyMap.KeyCount];
    private readonly object _sync = new();
    private readonly AutoResetEvent _wake = new(false);
    private Thread? _liveThread;
    private long _lastWriteTick;
    private bool _hasSent;
    private bool _hasLiveData;
    private bool _firstUpdateLogged;
    private bool _firstLiveFrameLogged;
    private bool _anyUpdateLogged;
    private bool _disposed;

    public AjazzAk820UpdateQueue(IDeviceUpdateTrigger updateTrigger, IAjazzAk820Sink transport, AjazzAk820Options options, ILogger? logger = null)
        : base(updateTrigger)
    {
        _transport = transport;
        _options = options;
        _logger = logger;

        // Initialize every key to the adjusted "off" color so an optional
        // brightness floor also applies to keys Artemis has not colored yet.
        (byte r, byte g, byte b) off = AjazzAk820ColorAdjustment.Apply((0, 0, 0), _options);
        for (int key = 0; key < AjazzAk820KeyMap.KeyCount; key++)
            _keyColors[key] = off;

        _logger?.Debug("AK820 update queue created (live={Live}, interval={Interval}ms, heartbeat={Heartbeat}ms)",
            _options.LiveUpdates, _options.LiveInterval.TotalMilliseconds, _options.HeartbeatInterval.TotalMilliseconds);

        if (_options.LiveUpdates)
        {
            _liveThread = new Thread(LiveLoop)
            {
                IsBackground = true,
                Name = "AJAZZ AK820 live update"
            };
            _liveThread.Start();
        }
    }

    protected override bool Update(ReadOnlySpan<(object key, Color color)> dataSet)
    {
        lock (_sync)
        {
            if (_disposed)
                return true;

            if (!_anyUpdateLogged)
            {
                _anyUpdateLogged = true;
                _logger?.Debug("AK820 queue Update called (dataset={Count})", dataSet.Length);
            }

            foreach ((object key, Color color) in dataSet)
            {
                if (key is not LedId ledId)
                    continue;

                int index = (int)ledId - (int)LedId.LedStripe1;
                if (index < 0 || index >= AjazzAk820KeyMap.KeyCount)
                    continue;

                _keyColors[index] = AjazzAk820ColorAdjustment.Apply((color.GetR(), color.GetG(), color.GetB()), _options);
            }

            if (_options.LiveUpdates)
            {
                if (dataSet.Length > 0)
                {
                    if (!_firstUpdateLogged)
                    {
                        _firstUpdateLogged = true;
                        _logger?.Debug("AK820 queue received first update ({Count} LEDs)", dataSet.Length);
                    }
                    _hasLiveData = true;
                    _wake.Set();
                }
                return true;
            }

            if (_hasSent && _keyColors.AsSpan().SequenceEqual(_lastSent))
                return true;

            long now = Environment.TickCount64;
            if (_lastWriteTick != 0 && now - _lastWriteTick < _options.MinimumWriteInterval.TotalMilliseconds)
                return true; // Retried by the next update

            _transport.ApplyPerKey(_keyColors);
            _keyColors.CopyTo(_lastSent, 0);
            _lastWriteTick = now;
            _hasSent = true;
            return true;
        }
    }

    private void LiveLoop()
    {
        Stopwatch clock = Stopwatch.StartNew();
        long lastSendMs = 0;
        bool hasSent = false;

        while (true)
        {
            bool shouldSend = false;
            int waitMs;
            lock (_sync)
            {
                if (_disposed)
                    return;

                if (!_hasLiveData)
                {
                    waitMs = 100;
                }
                else
                {
                    long now = clock.ElapsedMilliseconds;
                    bool different = !hasSent || !_keyColors.AsSpan().SequenceEqual(_lastSent);
                    long intervalMs = (long)(different
                        ? _options.LiveInterval.TotalMilliseconds
                        : _options.HeartbeatInterval.TotalMilliseconds);
                    long due = hasSent ? lastSendMs + intervalMs : 0;

                    if (now >= due)
                    {
                        _keyColors.CopyTo(_sendBuffer, 0);
                        shouldSend = true;
                        waitMs = 0;
                    }
                    else
                    {
                        waitMs = (int)Math.Clamp(due - now, 1, 100);
                    }
                }
            }

            if (shouldSend)
            {
                try
                {
                    _transport.ApplyLivePerKey(_sendBuffer);
                    lock (_sync)
                    {
                        _sendBuffer.CopyTo(_lastSent, 0);
                        hasSent = true;
                        lastSendMs = clock.ElapsedMilliseconds;
                    }
                    if (!_firstLiveFrameLogged)
                    {
                        _firstLiveFrameLogged = true;
                        _logger?.Debug("AK820 first live frame sent");
                    }
                }
                catch (Exception e)
                {
                    // The device may be busy or disconnected; retry later.
                    _logger?.Debug(e, "AK820 live frame failed: {Message}", e.Message);
                    Thread.Sleep(100);
                }
                continue;
            }

            try
            {
                _wake.WaitOne(waitMs);
            }
            catch (ObjectDisposedException)
            {
                // Dispose won the race while this thread was still running.
                return;
            }
        }
    }

    public override void Dispose()
    {
        Thread? thread;
        lock (_sync)
        {
            if (_disposed)
            {
                base.Dispose();
                return;
            }

            _disposed = true;
            thread = _liveThread;
            _liveThread = null;
        }

        _logger?.Debug("AK820 update queue disposing");
        _wake.Set();
        if (thread != null && thread.IsAlive && thread != Thread.CurrentThread)
            thread.Join(2000);
        _wake.Dispose();
        base.Dispose();
    }
}

