using KvkkLint.Core;
using KvkkLint.Core.Config;

namespace KvkkLint.Tests;

internal static class Lint
{
    public static IReadOnlyList<Finding> Html(string markup, KvkkLintConfig? config = null) =>
        new KvkkScanner(config).ScanText(markup, "test.html");

    public static IReadOnlyList<Finding> File(string text, string name, KvkkLintConfig? config = null) =>
        new KvkkScanner(config).ScanText(text, name);

    public static string[] Ids(this IEnumerable<Finding> findings) => findings.Select(f => f.RuleId).ToArray();

    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !System.IO.File.Exists(Path.Combine(dir.FullName, "KvkkLint.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    /// <summary>A contact form that passes every rule; tests mutate one aspect at a time.</summary>
    public const string Notice = """<p><a href="/aydinlatma-metni">Aydınlatma Metni</a></p>""";
}

internal sealed class TempDir : IDisposable
{
    public TempDir()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kvkklint-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string Write(string relative, string content)
    {
        var full = System.IO.Path.Combine(Path, relative);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
        System.IO.File.WriteAllText(full, content);
        return full;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
