using System.Reflection;
using System.Text.Json;
using KvkkLint.Mcp;
using ModelContextProtocol.Server;

namespace KvkkLint.Tests;

public class McpToolTests
{
    [Fact]
    public void Check_snippet_reports_problems_with_line_numbers()
    {
        var text = KvkkLintTools.CheckSnippet("""
            <form>
              <input type="email" name="email">
              <label><input type="checkbox" checked> Kampanya e-postaları almak istiyorum</label>
            </form>
            """);
        Assert.Contains("2 problem(s)", text);
        Assert.Contains("line 1: KVKK001", text);
        Assert.Contains("line 3: KVKK004", text);
        Assert.Contains("not legal advice", text);
    }

    [Fact]
    public void Check_snippet_understands_jsx_and_turkish()
    {
        var text = KvkkLintTools.CheckSnippet("""<form><input type="checkbox" defaultChecked /> I agree</form>""", "tsx", "tr");
        Assert.Contains("KVKK002", text);
        Assert.Contains("önceden işaretlenmiş", text);
    }

    [Fact]
    public void Check_snippet_clean_result()
    {
        Assert.StartsWith("No KVKK problems found.", KvkkLintTools.CheckSnippet("<p>Merhaba</p>"));
    }

    [Fact]
    public void Scan_path_returns_json_findings()
    {
        var json = KvkkLintTools.ScanPath(Path.Combine(Lint.RepoRoot(), "samples", "bad-site"));
        using var doc = JsonDocument.Parse(json);
        Assert.True(doc.RootElement.GetProperty("findings").GetArrayLength() >= 8);
    }

    [Fact]
    public void Scan_path_reports_errors_as_json()
    {
        using var doc = JsonDocument.Parse(KvkkLintTools.ScanPath("/no/such/dir"));
        Assert.Contains("not found", doc.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public void Tools_are_exposed_with_expected_names()
    {
        var names = typeof(KvkkLintTools).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Select(m => m.GetCustomAttribute<McpServerToolAttribute>()?.Name)
            .Where(n => n is not null)
            .ToHashSet();
        Assert.Superset(new HashSet<string?> { "scan_path", "check_snippet", "list_rules" }, names);
        Assert.Contains("KVKK008", KvkkLintTools.ListRules());
    }
}
