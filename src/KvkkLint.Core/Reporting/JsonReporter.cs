using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KvkkLint.Core.Reporting;

public static class JsonReporter
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static object ToModel(ScanResult result) => new
    {
        tool = "kvkklint",
        version = VersionInfo.Version,
        filesScanned = result.FilesScanned,
        summary = new
        {
            errors = result.Count(Severity.Error),
            warnings = result.Count(Severity.Warning),
            infos = result.Count(Severity.Info),
        },
        findings = result.Findings.Select(f => new
        {
            ruleId = f.RuleId,
            severity = f.Severity,
            file = f.File,
            line = f.Line,
            column = f.Column,
            message = f.MessageEn,
            messageTr = f.MessageTr,
            helpUri = Rules.RuleSet.Find(f.RuleId)?.HelpUri,
        }),
    };

    public static string Render(ScanResult result) => JsonSerializer.Serialize(ToModel(result), Options);
}
