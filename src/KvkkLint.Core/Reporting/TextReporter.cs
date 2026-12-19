namespace KvkkLint.Core.Reporting;

/// <summary>Human-readable output: <c>file:line:col  severity  RULE  message</c>.</summary>
public static class TextReporter
{
    private const string Reset = "\u001b[0m";
    private const string Red = "\u001b[31m";
    private const string Yellow = "\u001b[33m";
    private const string Cyan = "\u001b[36m";
    private const string Dim = "\u001b[2m";
    private const string Bold = "\u001b[1m";
    private const string Green = "\u001b[32m";

    public static void Write(ScanResult result, TextWriter writer, bool color, string lang = "en")
    {
        string C(string code, string text) => color ? code + text + Reset : text;

        foreach (var group in result.Findings.GroupBy(f => f.File))
        {
            writer.WriteLine(C(Bold, group.Key));
            foreach (var f in group)
            {
                var (label, code) = f.Severity switch
                {
                    Severity.Error => ("error  ", Red),
                    Severity.Warning => ("warning", Yellow),
                    _ => ("info   ", Cyan),
                };
                writer.WriteLine($"  {C(Dim, $"{f.File}:{f.Line}:{f.Column}")}  {C(code, label)}  {C(Bold, f.RuleId)}  {f.Message(lang)}");
            }

            writer.WriteLine();
        }

        var errors = result.Count(Severity.Error);
        var warnings = result.Count(Severity.Warning);
        var infos = result.Count(Severity.Info);
        if (result.Findings.Count == 0)
        {
            writer.WriteLine(C(Green, lang == "tr"
                ? $"✔ {result.FilesScanned} dosya tarandı, sorun bulunamadı."
                : $"✔ {result.FilesScanned} file(s) scanned, no problems found."));
            return;
        }

        var summary = lang == "tr"
            ? $"✖ {result.FilesScanned} dosyada {result.Findings.Count} sorun ({errors} hata, {warnings} uyarı, {infos} bilgi)"
            : $"✖ {result.Findings.Count} problem(s) in {result.FilesScanned} file(s) ({errors} error(s), {warnings} warning(s), {infos} info)";
        writer.WriteLine(C(errors > 0 ? Red : Yellow, summary));
        writer.WriteLine(C(Dim, lang == "tr"
            ? "Bu araç hukuki görüş değildir; metinlerinizi bir avukata kontrol ettirin."
            : "Not legal advice; have your notices reviewed by a lawyer."));
    }
}
