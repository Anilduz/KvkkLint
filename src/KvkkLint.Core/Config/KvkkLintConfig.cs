using System.Text.Json;
using System.Text.Json.Serialization;

namespace KvkkLint.Core.Config;

/// <summary>Contents of a <c>.kvkklint.json</c> file.</summary>
public sealed class KvkkLintConfig
{
    public const string FileName = ".kvkklint.json";

    /// <summary>Paths that are never scanned, whatever the config says.</summary>
    public static readonly IReadOnlyList<string> DefaultIgnores =
    [
        "**/node_modules/**", "**/bin/**", "**/obj/**", "**/.git/**", "**/dist/**", "**/build/**",
        "**/.next/**", "**/.nuxt/**", "**/out/**", "**/vendor/**", "**/wwwroot/lib/**", "**/coverage/**",
    ];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>Glob patterns (relative to the scan root) to skip, in addition to <see cref="DefaultIgnores"/>.</summary>
    [JsonPropertyName("ignore")]
    public List<string> Ignore { get; set; } = [];

    /// <summary>Rule id → "off" | "info" | "warning" | "error".</summary>
    [JsonPropertyName("rules")]
    public Dictionary<string, string> Rules { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public static KvkkLintConfig Empty => new();

    public static KvkkLintConfig Parse(string json)
    {
        var config = JsonSerializer.Deserialize<KvkkLintConfig>(json, JsonOptions) ?? new KvkkLintConfig();
        config.Rules = new Dictionary<string, string>(config.Rules, StringComparer.OrdinalIgnoreCase);
        foreach (var (id, value) in config.Rules)
        {
            if (!TryParseSeverity(value, out _))
            {
                throw new FormatException($"{FileName}: unknown severity '{value}' for rule {id}. Use off, info, warning or error.");
            }
        }

        return config;
    }

    public static KvkkLintConfig Load(string path) => Parse(File.ReadAllText(path));

    /// <summary>Looks for <c>.kvkklint.json</c> in <paramref name="directory"/> and its parents.</summary>
    public static string? Discover(string directory)
    {
        var dir = new DirectoryInfo(directory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, FileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            if (Directory.Exists(Path.Combine(dir.FullName, ".git")))
            {
                return null;
            }

            dir = dir.Parent;
        }

        return null;
    }

    public Severity SeverityFor(string ruleId, Severity defaultSeverity) =>
        Rules.TryGetValue(ruleId, out var value) && TryParseSeverity(value, out var s) ? s : defaultSeverity;

    public static bool TryParseSeverity(string? value, out Severity severity)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "off" or "none" or "false":
                severity = Severity.Off;
                return true;
            case "info" or "note":
                severity = Severity.Info;
                return true;
            case "warn" or "warning":
                severity = Severity.Warning;
                return true;
            case "error":
                severity = Severity.Error;
                return true;
            default:
                severity = Severity.Off;
                return false;
        }
    }
}
