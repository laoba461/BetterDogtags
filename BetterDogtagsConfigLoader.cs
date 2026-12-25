using System.Text;
using System.Text.Json;

namespace BetterDogtags;

internal static class BetterDogtagsConfigLoader
{
    public const string FileName = "config.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true
    };

    public static BetterDogtagsConfig Load(string configPath, out string? warning)
    {
        warning = null;

        if (!File.Exists(configPath))
        {
            warning = $"Config file not found at '{configPath}'. Using built-in defaults.";
            return new BetterDogtagsConfig();
        }

        try
        {
            var text = File.ReadAllText(configPath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(text))
            {
                warning = $"Config file '{configPath}' is empty. Using built-in defaults.";
                return new BetterDogtagsConfig();
            }

            var config = JsonSerializer.Deserialize<BetterDogtagsConfig>(text, JsonOptions);
            if (config is null)
            {
                warning = $"Config file '{configPath}' deserialized to null. Using built-in defaults.";
                return new BetterDogtagsConfig();
            }

            return config;
        }
        catch (Exception ex)
        {
            warning = $"Could not read config file '{configPath}': {ex.Message} Using built-in defaults.";
            return new BetterDogtagsConfig();
        }
    }
}
