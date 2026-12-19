using System.ComponentModel;
using System.Text;
using KvkkLint.Core;
using KvkkLint.Core.Parsing;
using KvkkLint.Core.Reporting;
using KvkkLint.Core.Rules;
using ModelContextProtocol.Server;

namespace KvkkLint.Mcp;

/// <summary>MCP tools. Plain static methods so they can be unit tested without a transport.</summary>
[McpServerToolType]
public static class KvkkLintTools
{
    private const string Disclaimer = "kvkklint is a heuristic linter, not legal advice; notices and consent texts should be reviewed by a lawyer.";

    [McpServerTool(Name = "scan_path", ReadOnly = true, Idempotent = true)]
    [Description("Scan a file or directory (HTML, Razor .cshtml/.razor, JSX/TSX, Vue) for Turkish KVKK form-compliance problems: missing aydınlatma metni link, pre-checked or bundled consent boxes, İYS consent, special-category data, TC kimlik no without purpose, tracking scripts without cookie consent, http:// form actions. Returns JSON findings.")]
    public static string ScanPath(
        [Description("Absolute or relative path of a file or directory to scan.")] string path)
    {
        try
        {
            var result = KvkkScanner.ScanPath(path);
            return JsonReporter.Render(result);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or System.Text.Json.JsonException)
        {
            return $$"""{"error": {{System.Text.Json.JsonSerializer.Serialize(ex.Message)}}}""";
        }
    }

    [McpServerTool(Name = "check_snippet", ReadOnly = true, Idempotent = true)]
    [Description("Check a form or page snippet you are about to write for KVKK problems before saving it. Returns a short list of findings with fixes, or a confirmation that nothing was found.")]
    public static string CheckSnippet(
        [Description("The markup or component source to check.")] string content,
        [Description("Template dialect: html, razor, cshtml, jsx, tsx or vue. Defaults to html.")] string? fileType = null,
        [Description("Message language: en or tr. Defaults to en.")] string? lang = null)
    {
        var kind = TemplateParser.KindFromName(fileType);
        var language = string.Equals(lang, "tr", StringComparison.OrdinalIgnoreCase) ? "tr" : "en";
        var name = "snippet" + kind switch
        {
            FileKind.Razor => ".cshtml",
            FileKind.Jsx => ".tsx",
            FileKind.Vue => ".vue",
            _ => ".html",
        };

        var findings = new KvkkScanner().ScanText(content, name, kind);
        var sb = new StringBuilder();
        if (findings.Count == 0)
        {
            sb.AppendLine(language == "tr" ? "KVKK sorunu bulunamadı." : "No KVKK problems found.");
        }
        else
        {
            sb.AppendLine(language == "tr" ? $"{findings.Count} sorun bulundu:" : $"{findings.Count} problem(s) found:");
            foreach (var f in findings)
            {
                var help = RuleSet.Find(f.RuleId)?.HelpUri;
                sb.AppendLine($"- line {f.Line}: {f.RuleId} [{f.Severity.ToString().ToLowerInvariant()}] {f.Message(language)} ({help})");
            }
        }

        sb.AppendLine(Disclaimer);
        return sb.ToString();
    }

    [McpServerTool(Name = "list_rules", ReadOnly = true, Idempotent = true)]
    [Description("List the kvkklint rules with ids, default severities and documentation links.")]
    public static string ListRules()
    {
        var sb = new StringBuilder();
        foreach (var d in RuleSet.All.Select(r => r.Descriptor))
        {
            sb.AppendLine($"{d.Id} ({d.DefaultSeverity.ToString().ToLowerInvariant()}): {d.TitleEn} / {d.TitleTr}. {d.DescriptionEn} {d.HelpUri}");
        }

        return sb.ToString();
    }
}
