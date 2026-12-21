using Artemis.Plugins.Colorful.Ajazz;
using RGB.NET.Core;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class AjazzAk820UpdateQueueTests
{
    private static AjazzAk820Options LiveOptions(int intervalMs = 15, int heartbeatMs = 80) => new()
    {
        LiveUpdates = true,
        LiveInterval = TimeSpan.FromMilliseconds(intervalMs),
        HeartbeatInterval = TimeSpan.FromMilliseconds(heartbeatMs)
    };

    private static AjazzAk820Options LegacyOptions(int intervalMs = 0) => new()
    {
        LiveUpdates = false,
        MinimumWriteInterval = TimeSpan.FromMilliseconds(intervalMs)
    };

    [Fact]
    public void LiveQueue_StreamsColorsAndSendsHeartbeats()
    {
        ImmediateUpdateTrigger trigger = new();
        FakeAjazzSink sink = new();
        AjazzAk820UpdateQueue queue = new(trigger, sink, LiveOptions());

        try
        {
            LedData.SendRaw(queue,
                ((object)LedId.LedStripe1, new Color((byte)200, (byte)0, (byte)0)),
                ((object)LedId.LedStripe82, new Color((byte)0, (byte)0, (byte)200)));

            TestWait.Until(() => sink.LiveFrameCount >= 1, "first live frame was not sent");
            (byte r, byte g, byte b)[] first = sink.LatestLiveFrame;
            Assert.Equal(AjazzAk820KeyMap.KeyCount, first.Length);
            Assert.Equal(((byte)200, (byte)0, (byte)0), first[0]);
            Assert.Equal(((byte)0, (byte)0, (byte)200), first[81]);
            Assert.All(first.Skip(1).Take(80), c => Assert.Equal(((byte)0, (byte)0, (byte)0), c));

            LedData.SendRaw(queue,
                ((object)LedId.LedStripe1, new Color((byte)0, (byte)200, (byte)0)),
                ("ignored-key", new Color((byte)255, (byte)255, (byte)255)));

            TestWait.Until(() => sink.LiveFrameCount > 1 && sink.LatestLiveFrame[0].g == 200, "updated live frame was not sent");
            Assert.Equal(((byte)0, (byte)0, (byte)200), sink.LatestLiveFrame[81]);

            int countBeforeHeartbeat = sink.LiveFrameCount;
            TestWait.Until(() => sink.LiveFrameCount > countBeforeHeartbeat, "heartbeat was not sent");
            Assert.True(sink.LiveCallCount >= 2);
        }
        finally
        {
            queue.Dispose();
        }

        int countAfterDispose = sink.LiveCallCount;
        Thread.Sleep(200);
        Assert.Equal(countAfterDispose, sink.LiveCallCount);
        queue.Dispose(); // idempotent
    }

    [Fact]
    public void LiveQueue_DoesNotSendBeforeFirstData()
    {
        ImmediateUpdateTrigger trigger = new();
        FakeAjazzSink sink = new();
        AjazzAk820UpdateQueue queue = new(trigger, sink, LiveOptions());

        Thread.Sleep(120);
        Assert.Equal(0, sink.LiveCallCount);

        queue.Dispose();
    }

    [Fact]
    public void LiveQueue_RetriesFailedWrites()
    {
        ImmediateUpdateTrigger trigger = new();
        FakeAjazzSink sink = new() { LiveFailuresToThrow = 2 };
        AjazzAk820UpdateQueue queue = new(trigger, sink, LiveOptions(intervalMs: 5, heartbeatMs: 500));

        try
        {
            LedData.Send(queue, (LedId.LedStripe2, new Color((byte)10, (byte)20, (byte)30)));

            TestWait.Until(() => sink.LiveFrameCount >= 1, "live frame was not retried after failures");
            Assert.True(sink.LiveCallCount >= 3);
            Assert.Equal(((byte)10, (byte)20, (byte)30), sink.LatestLiveFrame[1]);
        }
        finally
        {
            queue.Dispose();
        }
    }

    [Fact]
    public void LiveQueue_AppliesConfiguredColorAdjustments()
    {
        ImmediateUpdateTrigger trigger = new();
        FakeAjazzSink sink = new();
        AjazzAk820Options options = new()
        {
            LiveUpdates = true,
            LiveInterval = TimeSpan.FromMilliseconds(5),
            HeartbeatInterval = TimeSpan.FromMilliseconds(500),
            BrightnessFloor = 16,
            Gamma = 0.5f,
            RedGain = 1.5f
        };
        AjazzAk820UpdateQueue queue = new(trigger, sink, options);

        try
        {
            LedData.Send(queue, (LedId.LedStripe1, new Color((byte)64, (byte)64, (byte)64)));

            TestWait.Until(() => sink.LiveFrameCount >= 1, "adjusted live frame was not sent");
            (byte r, byte g, byte b)[] frame = sink.LatestLiveFrame;
            Assert.Equal(AjazzAk820KeyMap.KeyCount, frame.Length);
            // Red: 64/255*1.5 = 0.376; sqrt = 0.613 -> 156. Green/blue: 64/255 = 0.251; sqrt = 0.501 -> 128. Floor 16 raises unset keys.
            Assert.Equal(((byte)156, (byte)128, (byte)128), frame[0]);
            Assert.Equal(((byte)16, (byte)16, (byte)16), frame[1]);
        }
        finally
        {
            queue.Dispose();
        }
    }

    [Fact]
    public void LegacyQueue_WritesThrottledBankAndSkipsUnchangedOrInvalid()
    {
        ImmediateUpdateTrigger trigger = new();
        FakeAjazzSink sink = new();
        AjazzAk820UpdateQueue queue = new(trigger, sink, LegacyOptions(intervalMs: 40));

        try
        {
            LedData.SendRaw(queue,
                ((object)LedId.LedStripe1, new Color((byte)10, (byte)0, (byte)0)),
                ((object)LedId.LedStripe83, new Color((byte)99, (byte)99, (byte)99)),
                ("invalid", new Color((byte)1, (byte)2, (byte)3)));

            Assert.Single(sink.PerKeyFrames);
            Assert.Equal(((byte)10, (byte)0, (byte)0), sink.PerKeyFrames[0][0]);
            Assert.Equal(((byte)0, (byte)0, (byte)0), sink.PerKeyFrames[0][1]);

            // Throttled: a new color within the interval is kept for the next update but not written yet.
            LedData.Send(queue, (LedId.LedStripe2, new Color((byte)0, (byte)20, (byte)0)));
            Assert.Single(sink.PerKeyFrames);

            Thread.Sleep(60);
            LedData.Send(queue, (LedId.LedStripe3, new Color((byte)0, (byte)0, (byte)30)));
            Assert.Equal(2, sink.PerKeyFrames.Count);
            Assert.Equal(((byte)10, (byte)0, (byte)0), sink.PerKeyFrames[1][0]);
            Assert.Equal(((byte)0, (byte)20, (byte)0), sink.PerKeyFrames[1][1]);
            Assert.Equal(((byte)0, (byte)0, (byte)30), sink.PerKeyFrames[1][2]);

            // Identical colours are skipped even after the throttle window.
            Thread.Sleep(60);
            LedData.Send(queue, (LedId.LedStripe3, new Color((byte)0, (byte)0, (byte)30)));
            Assert.Equal(2, sink.PerKeyFrames.Count);
        }
        finally
        {
            queue.Dispose();
        }
    }

    [Fact]
    public void LegacyQueue_ZeroIntervalWritesEveryChange()
    {
        ImmediateUpdateTrigger trigger = new();
        FakeAjazzSink sink = new();
        AjazzAk820UpdateQueue queue = new(trigger, sink, LegacyOptions());

        try
        {
            LedData.Send(queue, (LedId.LedStripe5, new Color((byte)1, (byte)2, (byte)3)));
            LedData.Send(queue, (LedId.LedStripe5, new Color((byte)4, (byte)5, (byte)6)));

            Assert.Equal(2, sink.PerKeyFrames.Count);
            Assert.Equal(((byte)1, (byte)2, (byte)3), sink.PerKeyFrames[0][4]);
            Assert.Equal(((byte)4, (byte)5, (byte)6), sink.PerKeyFrames[1][4]);
        }
        finally
        {
            queue.Dispose();
        }
    }
}
