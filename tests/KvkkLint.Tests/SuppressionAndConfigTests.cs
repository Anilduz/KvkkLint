using KvkkLint.Core;
using KvkkLint.Core.Config;

namespace KvkkLint.Tests;

public class SuppressionTests
{
    [Fact]
    public void Disable_next_line_with_rule_id_suppresses_that_rule_only()
    {
        var html = """
            <!-- kvkklint-disable-next-line KVKK001 -->
            <form action="http://example.com/x"><input type="email"></form>
            """;
        Assert.Equal(["KVKK008"], Lint.Html(html).Ids());
    }

    [Fact]
    public void Disable_next_line_without_ids_suppresses_everything_on_that_line()
    {
        var html = """
            <!-- kvkklint-disable-next-line -->
            <form action="http://example.com/x"><input type="email"></form>
            """;
        Assert.Empty(Lint.Html(html));
    }

    [Fact]
    public void Jsx_comment_suppression_works()
    {
        var tsx = """
            export const A = () => (
              <div>
                {/* kvkklint-disable-next-line KVKK001 -- notice is in the modal */}
                <form><input name="email" /></form>
              </div>
            );
            """;
        Assert.Empty(Lint.File(tsx, "A.tsx"));
    }

    [Fact]
    public void Razor_comment_suppression_works()
    {
        var razor = "@* kvkklint-disable-next-line KVKK001 *@\n<form><input asp-for=\"Email\" /></form>";
        Assert.Empty(Lint.File(razor, "A.cshtml"));
    }

    [Fact]
    public void Disable_file_suppresses_listed_rules_everywhere()
    {
        var html = "<!-- kvkklint-disable-file KVKK007 -->\n<script src=\"https://mc.yandex.ru/metrika/tag.js\"></script>\n<form><input type=\"email\"></form>";
        Assert.Equal(["KVKK001"], Lint.Html(html).Ids());
    }

    [Fact]
    public void Suppression_on_wrong_line_does_nothing()
    {
        var html = "<!-- kvkklint-disable-next-line KVKK001 -->\n\n<form><input type=\"email\"></form>";
        Assert.Equal(["KVKK001"], Lint.Html(html).Ids());
    }
}

public class ConfigTests
{
    [Fact]
    public void Rule_can_be_turned_off_or_downgraded()
    {
        var config = KvkkLintConfig.Parse("""
            {
              // comments are allowed
              "rules": { "KVKK001": "off", "kvkk008": "warning" },
            }
            """);
        var f = Lint.Html("""<form action="http://example.com/x"><input type="email"></form>""", config);
        var only = Assert.Single(f);
        Assert.Equal("KVKK008", only.RuleId);
        Assert.Equal(Severity.Warning, only.Severity);
    }

    [Fact]
    public void Unknown_severity_is_rejected()
    {
        Assert.Throws<FormatException>(() => KvkkLintConfig.Parse("""{ "rules": { "KVKK001": "loud" } }"""));
    }

    [Fact]
    public void Ignore_globs_and_default_ignores_are_applied()
    {
        using var dir = new TempDir();
        const string bad = """<form><input type="email"></form>""";
        dir.Write("site/index.html", bad);
        dir.Write("site/legacy/old.html", bad);
        dir.Write("node_modules/pkg/demo.html", bad);
        dir.Write("notes.txt", bad);
        dir.Write(".kvkklint.json", """{ "ignore": ["site/legacy/**"] }""");

        var result = KvkkScanner.ScanPath(dir.Path);

        Assert.Equal(1, result.FilesScanned);
        Assert.Equal("site/index.html", Assert.Single(result.Findings).File);
    }

    [Fact]
    public void Config_is_discovered_from_parent_directory()
    {
        using var dir = new TempDir();
        dir.Write(".kvkklint.json", """{ "rules": { "KVKK001": "off" } }""");
        var file = dir.Write("web/pages/a.html", """<form><input type="email"></form>""");

        Assert.Empty(KvkkScanner.ScanPath(file).Findings);
    }
}
