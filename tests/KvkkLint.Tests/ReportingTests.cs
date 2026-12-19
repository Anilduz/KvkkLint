using System.Text.Json;
using KvkkLint.Core;
using KvkkLint.Core.Reporting;

namespace KvkkLint.Tests;

public class ReportingTests
{
    private static ScanResult Sample() => new(
        Path.GetTempPath(),
        1,
        new KvkkScanner().ScanText("""<form action="http://example.com/x"><input type="email"></form>""", "pages/contact.html"));

    [Fact]
    public void Sarif_has_the_shape_github_expects()
    {
        using var doc = JsonDocument.Parse(SarifReporter.Render(Sample()));
        var root = doc.RootElement;
        Assert.Equal("2.1.0", root.GetProperty("version").GetString());
        Assert.Contains("sarif", root.GetProperty("$schema").GetString());

        var run = root.GetProperty("runs")[0];
        var driver = run.GetProperty("tool").GetProperty("driver");
        Assert.Equal("kvkklint", driver.GetProperty("name").GetString());
        Assert.Equal(8, driver.GetProperty("rules").GetArrayLength());
        Assert.StartsWith("https://", driver.GetProperty("rules")[0].GetProperty("helpUri").GetString());

        var results = run.GetProperty("results");
        Assert.Equal(2, results.GetArrayLength());
        var first = results[0];
        Assert.Equal("KVKK001", first.GetProperty("ruleId").GetString());
        Assert.Equal(0, first.GetProperty("ruleIndex").GetInt32());
        Assert.Equal("error", first.GetProperty("level").GetString());
        var location = first.GetProperty("locations")[0].GetProperty("physicalLocation");
        Assert.Equal("pages/contact.html", location.GetProperty("artifactLocation").GetProperty("uri").GetString());
        Assert.Equal("%SRCROOT%", location.GetProperty("artifactLocation").GetProperty("uriBaseId").GetString());
        Assert.Equal(1, location.GetProperty("region").GetProperty("startLine").GetInt32());
        Assert.StartsWith("file://", run.GetProperty("originalUriBaseIds").GetProperty("%SRCROOT%").GetProperty("uri").GetString());
    }

    [Fact]
    public void Sarif_uses_turkish_messages_when_asked()
    {
        using var doc = JsonDocument.Parse(SarifReporter.Render(Sample(), "tr"));
        var text = doc.RootElement.GetProperty("runs")[0].GetProperty("results")[0].GetProperty("message").GetProperty("text").GetString();
        Assert.Contains("aydınlatma", text);
    }

    [Fact]
    public void Json_report_contains_both_languages_and_summary()
    {
        using var doc = JsonDocument.Parse(JsonReporter.Render(Sample()));
        Assert.Equal(2, doc.RootElement.GetProperty("summary").GetProperty("errors").GetInt32());
        var f = doc.RootElement.GetProperty("findings")[0];
        Assert.Equal("error", f.GetProperty("severity").GetString());
        Assert.False(string.IsNullOrEmpty(f.GetProperty("messageTr").GetString()));
    }

    [Fact]
    public void Text_report_has_file_line_and_disclaimer_without_color()
    {
        var sw = new StringWriter();
        TextReporter.Write(Sample(), sw, color: false);
        var text = sw.ToString();
        Assert.Contains("pages/contact.html:1:1", text);
        Assert.Contains("KVKK008", text);
        Assert.Contains("Not legal advice", text);
        Assert.DoesNotContain("\u001b[", text);
    }
}
