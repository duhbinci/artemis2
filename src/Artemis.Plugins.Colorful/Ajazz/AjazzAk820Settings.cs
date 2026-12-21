using System.Text.Json;

namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Optional keyboard settings read from the plugin's config.json.
/// </summary>
public static class AjazzAk820Settings
{
    /// <summary>
    /// Default minimum interval between keyboard writes. The keyboard stores
    /// lighting in flash, so frequent writes wear it out.
    /// </summary>
    public const int DefaultMinimumWriteIntervalSeconds = 300;

    public static TimeSpan LoadMinimumWriteInterval(string path)
    {
        if (!File.Exists(path))
            return TimeSpan.FromSeconds(DefaultMinimumWriteIntervalSeconds);

        try
        {
            SettingsDto? dto = JsonSerializer.Deserialize<SettingsDto>(
                File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (dto?.KeyboardMinIntervalSeconds is int seconds)
                return TimeSpan.FromSeconds(Math.Max(0, seconds));
        }
        catch
        {
            // Invalid config falls back to the default.
        }

        return TimeSpan.FromSeconds(DefaultMinimumWriteIntervalSeconds);
    }

    private sealed class SettingsDto
    {
        public int? KeyboardMinIntervalSeconds { get; set; }
    }
}
