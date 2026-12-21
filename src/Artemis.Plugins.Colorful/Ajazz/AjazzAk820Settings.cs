using System.Text.Json;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Keyboard update options read from the plugin's config.json.
/// </summary>
public sealed class AjazzAk820Options
{
    /// <summary>
    /// When true (default), per-key colours are streamed through the RAM-only
    /// live frame path (0x20), so no flash writes occur while Artemis runs.
    /// </summary>
    public bool LiveUpdates { get; init; } = true;

    /// <summary>Minimum interval between live frames while colours are changing.</summary>
    public TimeSpan LiveInterval { get; init; } = TimeSpan.FromMilliseconds(AjazzAk820Settings.DefaultLiveIntervalMs);

    /// <summary>
    /// Interval for resending the last live frame when colours are unchanged.
    /// The keyboard drops its live staging state after a few seconds without a
    /// live frame and reverts to the stored flash bank.
    /// </summary>
    public TimeSpan HeartbeatInterval { get; init; } = TimeSpan.FromMilliseconds(AjazzAk820Settings.DefaultHeartbeatIntervalMs);

    /// <summary>
    /// Minimum interval between persistent colour-bank writes (0x23) when live
    /// updates are disabled. Kept for the optional flash-persisted path.
    /// </summary>
    public TimeSpan MinimumWriteInterval { get; init; } = TimeSpan.FromSeconds(AjazzAk820Settings.DefaultMinimumWriteIntervalSeconds);

    /// <summary>
    /// Optional per-channel brightness floor (0-255). Zero keeps colors accurate;
    /// higher values keep dark screen content faintly visible on the keyboard.
    /// </summary>
    public byte BrightnessFloor { get; init; }

    /// <summary>
    /// Optional gamma for keyboard live frames. 1 is accurate; values below 1
    /// brighten midtones.
    /// </summary>
    public float Gamma { get; init; } = 1f;

    /// <summary>
    /// Optional red gain for keyboard live frames. 1 is accurate; the AK820
    /// firmware scales live-frame red to about 170/255, so ~1.5 compensates it.
    /// </summary>
    public float RedGain { get; init; } = 1f;
}

/// <summary>
/// Loads optional keyboard settings from the plugin's config.json.
/// </summary>
public static class AjazzAk820Settings
{
    public const int DefaultLiveIntervalMs = 60;
    public const int DefaultHeartbeatIntervalMs = 1000;
    public const int DefaultMinimumWriteIntervalSeconds = 300;

    public static AjazzAk820Options Load(string path)
    {
        AjazzAk820Options defaults = new();
        if (!File.Exists(path))
            return defaults;

        try
        {
            SettingsDto? dto = JsonSerializer.Deserialize<SettingsDto>(
                File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (dto == null)
                return defaults;

            int liveIntervalMs = Math.Max(0, dto.KeyboardLiveIntervalMs ?? DefaultLiveIntervalMs);
            int heartbeatMs = Math.Max(liveIntervalMs, Math.Max(100, dto.KeyboardLiveHeartbeatMs ?? DefaultHeartbeatIntervalMs));
            int minimumWriteSeconds = Math.Max(0, dto.KeyboardMinIntervalSeconds ?? DefaultMinimumWriteIntervalSeconds);
            int brightnessFloor = Math.Clamp(dto.KeyboardBrightnessFloor ?? 0, 0, 255);
            float gamma = Math.Clamp(dto.KeyboardGamma ?? 1f, 0.1f, 5f);
            float redGain = Math.Clamp(dto.KeyboardRedGain ?? 1f, 0.5f, 2f);

            return new AjazzAk820Options
            {
                LiveUpdates = dto.KeyboardLiveUpdates ?? true,
                LiveInterval = TimeSpan.FromMilliseconds(liveIntervalMs),
                HeartbeatInterval = TimeSpan.FromMilliseconds(heartbeatMs),
                MinimumWriteInterval = TimeSpan.FromSeconds(minimumWriteSeconds),
                BrightnessFloor = (byte)brightnessFloor,
                Gamma = gamma,
                RedGain = redGain
            };
        }
        catch
        {
            // Invalid config falls back to the defaults.
            return defaults;
        }
    }

    private sealed class SettingsDto
    {
        public bool? KeyboardLiveUpdates { get; set; }
        public int? KeyboardLiveIntervalMs { get; set; }
        public int? KeyboardLiveHeartbeatMs { get; set; }
        public int? KeyboardMinIntervalSeconds { get; set; }
        public int? KeyboardBrightnessFloor { get; set; }
        public float? KeyboardGamma { get; set; }
        public float? KeyboardRedGain { get; set; }
    }
}
