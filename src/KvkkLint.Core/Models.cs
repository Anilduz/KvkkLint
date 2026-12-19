namespace KvkkLint.Core;

/// <summary>How serious a finding is. <see cref="Off"/> only appears in configuration.</summary>
public enum Severity
{
    Off = 0,
    Info = 1,
    Warning = 2,
    Error = 3,
}

/// <summary>The template dialect a file is parsed as.</summary>
public enum FileKind
{
    Html,
    Razor,
    Jsx,
    Vue,
}

/// <summary>A single problem found in a file.</summary>
public sealed record Finding(
    string RuleId,
    Severity Severity,
    string File,
    int Line,
    int Column,
    string MessageEn,
    string MessageTr)
{
    public string Message(string lang) => lang.StartsWith("tr", StringComparison.OrdinalIgnoreCase) ? MessageTr : MessageEn;
}

/// <summary>The outcome of scanning a file or a directory tree.</summary>
public sealed record ScanResult(string Root, int FilesScanned, IReadOnlyList<Finding> Findings)
{
    public int Count(Severity severity) => Findings.Count(f => f.Severity == severity);

    /// <summary>True when any finding is at or above <paramref name="threshold"/>.</summary>
    public bool HasFindingsAtOrAbove(Severity threshold) =>
        threshold != Severity.Off && Findings.Any(f => f.Severity >= threshold);
}
