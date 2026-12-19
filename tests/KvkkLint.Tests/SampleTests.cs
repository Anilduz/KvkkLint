using KvkkLint.Core;
using KvkkLint.Core.Rules;

namespace KvkkLint.Tests;

public class SampleTests
{
    [Fact]
    public void Bad_site_triggers_every_rule()
    {
        var result = KvkkScanner.ScanPath(Path.Combine(Lint.RepoRoot(), "samples", "bad-site"));
        var fired = result.Findings.Select(f => f.RuleId).ToHashSet();
        foreach (var rule in RuleSet.All)
        {
            Assert.Contains(rule.Descriptor.Id, fired);
        }
    }

    [Fact]
    public void Good_site_is_clean()
    {
        var result = KvkkScanner.ScanPath(Path.Combine(Lint.RepoRoot(), "samples", "good-site"));
        Assert.Empty(result.Findings);
        Assert.Equal(5, result.FilesScanned);
    }

    [Fact]
    public void Every_rule_has_a_docs_page()
    {
        foreach (var rule in RuleSet.All)
        {
            var page = Path.Combine(Lint.RepoRoot(), "docs", "rules", rule.Descriptor.Id + ".md");
            Assert.True(File.Exists(page), $"missing {page}");
        }
    }
}
