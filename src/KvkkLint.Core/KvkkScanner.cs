using KvkkLint.Core.Config;
using KvkkLint.Core.Parsing;
using KvkkLint.Core.Rules;
using Microsoft.Extensions.FileSystemGlobbing;

namespace KvkkLint.Core;

/// <summary>Entry point: scans files, directories or in-memory snippets.</summary>
public sealed class KvkkScanner
{
    private readonly KvkkLintConfig _config;
    private readonly IReadOnlyList<IRule> _rules;

    public KvkkScanner(KvkkLintConfig? config = null, IReadOnlyList<IRule>? rules = null)
    {
        _config = config ?? KvkkLintConfig.Empty;
        _rules = rules ?? RuleSet.All;
    }

    public KvkkLintConfig Config => _config;

    /// <summary>
    /// Scans a single file or every supported file under a directory.
    /// If no config was passed, <c>.kvkklint.json</c> is discovered from the path upwards.
    /// </summary>
    public static ScanResult ScanPath(string path, KvkkLintConfig? config = null)
    {
        var full = Path.GetFullPath(path);
        var isFile = File.Exists(full);
        if (!isFile && !Directory.Exists(full))
        {
            throw new FileNotFoundException($"Path not found: {path}", path);
        }

        var root = isFile ? Path.GetDirectoryName(full)! : full;
        if (config is null)
        {
            var discovered = KvkkLintConfig.Discover(root);
            config = discovered is null ? KvkkLintConfig.Empty : KvkkLintConfig.Load(discovered);
        }

        var scanner = new KvkkScanner(config);
        var files = isFile ? [full] : scanner.EnumerateFiles(root);
        var findings = new List<Finding>();
        foreach (var file in files)
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            findings.AddRange(scanner.ScanText(File.ReadAllText(file), relative));
        }

        return new ScanResult(root, files.Count, Sort(findings));
    }

    public List<string> EnumerateFiles(string root)
    {
        var matcher = new Matcher(StringComparison.OrdinalIgnoreCase);
        foreach (var ext in TemplateParser.SupportedExtensions)
        {
            matcher.AddInclude("**/*" + ext);
        }

        matcher.AddExcludePatterns(KvkkLintConfig.DefaultIgnores);
        matcher.AddExcludePatterns(_config.Ignore);
        return matcher.GetResultsInFullPath(root).OrderBy(p => p, StringComparer.Ordinal).ToList();
    }

    /// <summary>Scans text as if it were a file called <paramref name="fileName"/> (the extension picks the parser).</summary>
    public IReadOnlyList<Finding> ScanText(string text, string fileName, FileKind? kind = null)
    {
        var fileKind = kind ?? (TemplateParser.TryGetKind(fileName, out var k) ? k : FileKind.Html);
        var parsed = TemplateParser.Parse(text, fileName, fileKind);
        var suppressions = Suppressions.Parse(text);
        var findings = new List<Finding>();

        foreach (var rule in _rules)
        {
            var d = rule.Descriptor;
            var severity = _config.SeverityFor(d.Id, d.DefaultSeverity);
            if (severity == Severity.Off)
            {
                continue;
            }

            foreach (var hit in rule.Analyze(parsed))
            {
                if (!suppressions.IsSuppressed(d.Id, hit.Line))
                {
                    findings.Add(new Finding(d.Id, severity, fileName, hit.Line, hit.Column, hit.MessageEn, hit.MessageTr));
                }
            }
        }

        return Sort(findings);
    }

    private static List<Finding> Sort(IEnumerable<Finding> findings) =>
        findings.OrderBy(f => f.File, StringComparer.Ordinal).ThenBy(f => f.Line).ThenBy(f => f.RuleId, StringComparer.Ordinal).ToList();
}
