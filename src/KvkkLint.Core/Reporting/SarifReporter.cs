using System.Text.Json;
using KvkkLint.Core.Rules;

namespace KvkkLint.Core.Reporting;

/// <summary>SARIF 2.1.0 output, accepted by GitHub code scanning.</summary>
public static class SarifReporter
{
    public const string SchemaUri = "https://json.schemastore.org/sarif-2.1.0.json";

    public static string Render(ScanResult result, string lang = "en")
    {
        var rules = RuleSet.All.Select(r => r.Descriptor).ToList();
        var sarif = new Dictionary<string, object>
        {
            ["$schema"] = SchemaUri,
            ["version"] = "2.1.0",
            ["runs"] = new object[]
            {
                new
                {
                    tool = new
                    {
                        driver = new
                        {
                            name = "kvkklint",
                            semanticVersion = VersionInfo.Version,
                            informationUri = "https://github.com/Anilduz/kvkklint",
                            rules = rules.Select(d => new
                            {
                                id = d.Id,
                                name = d.Name,
                                shortDescription = new { text = lang == "tr" ? d.TitleTr : d.TitleEn },
                                fullDescription = new { text = d.DescriptionEn },
                                helpUri = d.HelpUri,
                                help = new { text = $"{d.TitleEn} / {d.TitleTr}. See {d.HelpUri}" },
                                defaultConfiguration = new { level = Level(d.DefaultSeverity) },
                                properties = new { tags = new[] { "privacy", "kvkk" }, precision = "medium" },
                            }),
                        },
                    },
                    originalUriBaseIds = new Dictionary<string, object>
                    {
                        ["%SRCROOT%"] = new { uri = new Uri(EnsureTrailingSlash(result.Root)).AbsoluteUri },
                    },
                    results = result.Findings.Select(f => new
                    {
                        ruleId = f.RuleId,
                        ruleIndex = rules.FindIndex(d => d.Id == f.RuleId),
                        level = Level(f.Severity),
                        message = new { text = f.Message(lang) },
                        locations = new[]
                        {
                            new
                            {
                                physicalLocation = new
                                {
                                    artifactLocation = new { uri = f.File, uriBaseId = "%SRCROOT%" },
                                    region = new { startLine = f.Line, startColumn = Math.Max(1, f.Column) },
                                },
                            },
                        },
                        partialFingerprints = new Dictionary<string, string>
                        {
                            ["kvkklint/v1"] = $"{f.RuleId}:{f.File}:{f.Line}",
                        },
                    }),
                },
            },
        };

        return JsonSerializer.Serialize(sarif, JsonReporter.Options);
    }

    public static string Level(Severity severity) => severity switch
    {
        Severity.Error => "error",
        Severity.Warning => "warning",
        Severity.Info => "note",
        _ => "none",
    };

    private static string EnsureTrailingSlash(string path) =>
        path.EndsWith(Path.DirectorySeparatorChar) || path.EndsWith('/') ? path : path + Path.DirectorySeparatorChar;
}
