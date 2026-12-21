using Artemis.Plugins.Colorful.Ajazz;
using Artemis.Plugins.Colorful.Hardware;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Tests;

internal sealed class ImmediateUpdateTrigger : IDeviceUpdateTrigger
{
    public double LastUpdateTime => 0;

    public event EventHandler<CustomUpdateData>? Starting;
    public event EventHandler<CustomUpdateData>? Update;

    public void Start() => Starting?.Invoke(this, new CustomUpdateData());

    public void TriggerHasData() => Update?.Invoke(this, new CustomUpdateData());

    public void Dispose()
    {
    }
}

internal sealed class NoopUpdateQueue : UpdateQueue
{
    public NoopUpdateQueue(IDeviceUpdateTrigger trigger)
        : base(trigger)
    {
    }

    protected override bool Update(ReadOnlySpan<(object key, Color color)> dataSet) => true;
}

internal sealed class FakeFeatureReportChannel : IFeatureReportChannel
{
    public List<byte[]> SetFeatureCalls { get; } = [];
    public int GetFeatureCalls { get; private set; }
    public int GetFeatureFailures { get; set; }
    public bool Disposed { get; private set; }

    public void SetFeature(byte[] buffer) => SetFeatureCalls.Add((byte[])buffer.Clone());

    public void GetFeature(byte[] buffer)
    {
        GetFeatureCalls++;
        if (GetFeatureFailures > 0)
        {
            GetFeatureFailures--;
            throw new IOException("simulated feature read failure");
        }

        Array.Clear(buffer);
    }

    public void Dispose() => Disposed = true;
}

internal sealed class FakeAjazzSink : IAjazzAk820Sink
{
    private readonly object _liveLock = new();
    private readonly List<(byte r, byte g, byte b)[]> _liveFrames = [];
    private int _liveCalls;

    public List<(byte r, byte g, byte b)[]> PerKeyFrames { get; } = [];
    public int LiveFailuresToThrow { get; set; }
    public int LiveCallCount => Volatile.Read(ref _liveCalls);

    public int LiveFrameCount
    {
        get
        {
            lock (_liveLock)
                return _liveFrames.Count;
        }
    }

    public (byte r, byte g, byte b)[] LatestLiveFrame
    {
        get
        {
            lock (_liveLock)
                return _liveFrames[^1];
        }
    }

    public (byte r, byte g, byte b)[][] LiveFramesSnapshot
    {
        get
        {
            lock (_liveLock)
                return _liveFrames.ToArray();
        }
    }

    public void ApplyPerKey(ReadOnlySpan<(byte r, byte g, byte b)> keyColors) =>
        PerKeyFrames.Add(keyColors.ToArray());

    public void ApplyLivePerKey(ReadOnlySpan<(byte r, byte g, byte b)> keyColors)
    {
        int call = Interlocked.Increment(ref _liveCalls);
        if (call <= LiveFailuresToThrow)
            throw new InvalidOperationException("simulated live write failure");

        lock (_liveLock)
            _liveFrames.Add(keyColors.ToArray());
    }
}

internal sealed class FakeColorfulSink : IColorfulFrameSink
{
    public List<byte[]> Frames { get; } = [];

    public void SendFrame(ReadOnlySpan<byte> rgbData) => Frames.Add(rgbData.ToArray());
}

internal sealed class FakeHidReportChannel : IHidReportChannel
{
    public List<byte[]> Writes { get; } = [];
    public bool Disposed { get; private set; }

    public void Write(byte[] buffer) => Writes.Add((byte[])buffer.Clone());

    public void Dispose() => Disposed = true;
}

internal static class TestWait
{
    public static void Until(Func<bool> condition, string message, int timeoutMs = 3000)
    {
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
                return;
            Thread.Sleep(5);
        }

        Assert.True(condition(), message);
    }
}

internal static class LedData
{
    public static void Send(UpdateQueue queue, params (LedId LedId, Color Color)[] values)
    {
        (object key, Color color)[] data = values.Select(v => ((object)v.LedId, v.Color)).ToArray();
        queue.SetData(data);
    }

    public static void SendRaw(UpdateQueue queue, params (object Key, Color Color)[] values) =>
        queue.SetData(values);
}
