using Artemis.Plugins.Colorful.Ajazz;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class AjazzAk820SettingsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ak820-tests-" + Guid.NewGuid().ToString("N"));

    public AjazzAk820SettingsTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        try { Directory.Delete(_directory, true); } catch { }
    }

    private string WriteConfig(string json)
    {
        string path = Path.Combine(_directory, "config.json");
        File.WriteAllText(path, json);
        return path;
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        AjazzAk820Options options = AjazzAk820Settings.Load(Path.Combine(_directory, "missing.json"));

        Assert.True(options.LiveUpdates);
        Assert.Equal(TimeSpan.FromMilliseconds(AjazzAk820Settings.DefaultLiveIntervalMs), options.LiveInterval);
        Assert.Equal(TimeSpan.FromMilliseconds(AjazzAk820Settings.DefaultHeartbeatIntervalMs), options.HeartbeatInterval);
        Assert.Equal(TimeSpan.FromSeconds(AjazzAk820Settings.DefaultMinimumWriteIntervalSeconds), options.MinimumWriteInterval);
    }

    [Fact]
    public void Load_InvalidJson_ReturnsDefaults()
    {
        string path = WriteConfig("{ not valid json");

        AjazzAk820Options options = AjazzAk820Settings.Load(path);

        Assert.True(options.LiveUpdates);
        Assert.Equal(60, options.LiveInterval.TotalMilliseconds);
        Assert.Equal(1000, options.HeartbeatInterval.TotalMilliseconds);
        Assert.Equal(300, options.MinimumWriteInterval.TotalSeconds);
    }

    [Fact]
    public void Load_NullJson_ReturnsDefaults()
    {
        string path = WriteConfig("null");

        AjazzAk820Options options = AjazzAk820Settings.Load(path);

        Assert.True(options.LiveUpdates);
        Assert.Equal(60, options.LiveInterval.TotalMilliseconds);
    }

    [Fact]
    public void Load_CustomValues_AreAppliedCaseInsensitively()
    {
        string path = WriteConfig("""
        {
          "keyboardLiveUpdates": false,
          "KEYBOARDLIVEINTERVALMS": 120,
          "keyboardLiveHeartbeatMs": 750,
          "keyboardMinIntervalSeconds": 42
        }
        """);

        AjazzAk820Options options = AjazzAk820Settings.Load(path);

        Assert.False(options.LiveUpdates);
        Assert.Equal(TimeSpan.FromMilliseconds(120), options.LiveInterval);
        Assert.Equal(TimeSpan.FromMilliseconds(750), options.HeartbeatInterval);
        Assert.Equal(TimeSpan.FromSeconds(42), options.MinimumWriteInterval);
    }

    [Fact]
    public void Load_ClampsInvalidIntervals()
    {
        string path = WriteConfig("""
        {
          "keyboardLiveIntervalMs": -5,
          "keyboardLiveHeartbeatMs": 25,
          "keyboardMinIntervalSeconds": -10
        }
        """);

        AjazzAk820Options options = AjazzAk820Settings.Load(path);

        Assert.Equal(TimeSpan.Zero, options.LiveInterval);
        Assert.Equal(TimeSpan.FromMilliseconds(100), options.HeartbeatInterval);
        Assert.Equal(TimeSpan.Zero, options.MinimumWriteInterval);
    }

    [Fact]
    public void Load_HeartbeatIsNeverShorterThanLiveInterval()
    {
        string path = WriteConfig("""
        {
          "keyboardLiveIntervalMs": 500,
          "keyboardLiveHeartbeatMs": 200
        }
        """);

        AjazzAk820Options options = AjazzAk820Settings.Load(path);

        Assert.Equal(TimeSpan.FromMilliseconds(500), options.LiveInterval);
        Assert.Equal(TimeSpan.FromMilliseconds(500), options.HeartbeatInterval);
    }

    [Fact]
    public void DefaultOptions_MatchDocumentedDefaults()
    {
        AjazzAk820Options options = new();

        Assert.True(options.LiveUpdates);
        Assert.Equal(TimeSpan.FromMilliseconds(60), options.LiveInterval);
        Assert.Equal(TimeSpan.FromMilliseconds(1000), options.HeartbeatInterval);
        Assert.Equal(TimeSpan.FromSeconds(300), options.MinimumWriteInterval);
        Assert.Equal((byte)0, options.BrightnessFloor);
        Assert.Equal(1f, options.Gamma);
        Assert.Equal(1f, options.RedGain);
    }

    [Fact]
    public void Load_ColorAdjustments_AreAppliedAndClamped()
    {
        string path = WriteConfig("""
        {
          "keyboardBrightnessFloor": 300,
          "keyboardGamma": 0.05,
          "keyboardRedGain": 5
        }
        """);

        AjazzAk820Options options = AjazzAk820Settings.Load(path);

        Assert.Equal((byte)255, options.BrightnessFloor);
        Assert.Equal(0.1f, options.Gamma);
        Assert.Equal(2f, options.RedGain);
    }

    [Fact]
    public void Load_NegativeColorAdjustments_AreClamped()
    {
        string path = WriteConfig("""
        {
          "keyboardBrightnessFloor": -1,
          "keyboardGamma": 0,
          "keyboardRedGain": 0.1
        }
        """);

        AjazzAk820Options options = AjazzAk820Settings.Load(path);

        Assert.Equal((byte)0, options.BrightnessFloor);
        Assert.Equal(0.1f, options.Gamma);
        Assert.Equal(0.5f, options.RedGain);
    }
}
