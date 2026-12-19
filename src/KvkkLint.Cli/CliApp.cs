using KvkkLint.Core;
using KvkkLint.Core.Config;
using KvkkLint.Core.Reporting;
using KvkkLint.Core.Rules;

namespace KvkkLint.Cli;

/// <summary>Command-line front end. Kept free of Console so it can be tested.</summary>
public static class CliApp
{
    public const int Ok = 0;
    public const int FindingsFound = 1;
    public const int UsageError = 2;

    private const string Usage = """
        kvkklint - KVKK form-compliance linter for web templates

        Usage:
          kvkklint scan <path> [options]   Scan a file or directory
          kvkklint rules                   List rules
          kvkklint --version

        Options:
          -f, --format <text|json|sarif>   Output format (default: text)
          -o, --output <file>              Write the report to a file instead of stdout
              --fail-on <error|warning|info|none>
                                           Exit with 1 when a finding at or above this level exists (default: error)
          -c, --config <file>              Use this .kvkklint.json instead of discovering one
              --lang <en|tr>               Message language (default: en)
              --no-color                   Disable ANSI colors (NO_COLOR is honoured too)

        Exit codes: 0 = clean, 1 = findings at or above --fail-on, 2 = usage or I/O error.
        Not legal advice; have your notices reviewed by a lawyer.
        """;

    public static int Run(string[] args, TextWriter stdout, TextWriter stderr, bool colorAllowed = false)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            stdout.WriteLine(Usage);
            return args.Length == 0 ? UsageError : Ok;
        }

        switch (args[0])
        {
            case "--version" or "-v" or "version":
                stdout.WriteLine(VersionInfo.Version);
                return Ok;
            case "rules":
                return ListRules(stdout);
            case "scan":
                return Scan(args[1..], stdout, stderr, colorAllowed);
            default:
                stderr.WriteLine($"Unknown command '{args[0]}'. Run 'kvkklint --help'.");
                return UsageError;
        }
    }

    private static int ListRules(TextWriter stdout)
    {
        foreach (var d in RuleSet.All.Select(r => r.Descriptor))
        {
            stdout.WriteLine($"{d.Id}  {d.DefaultSeverity.ToString().ToLowerInvariant(),-7}  {d.TitleEn}");
            stdout.WriteLine($"{"",17}{d.TitleTr}");
        }

        return Ok;
    }

    private static int Scan(string[] args, TextWriter stdout, TextWriter stderr, bool colorAllowed)
    {
        string? path = null, output = null, configPath = null;
        var format = "text";
        var lang = "en";
        var failOn = Severity.Error;
        var color = colorAllowed && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            string Next()
            {
                if (i + 1 >= args.Length)
                {
                    throw new ArgumentException($"Option {arg} needs a value.");
                }

                return args[++i];
            }

            try
            {
                switch (arg)
                {
                    case "-f" or "--format":
                        format = Next().ToLowerInvariant();
                        if (format is not ("text" or "json" or "sarif"))
                        {
                            throw new ArgumentException($"Unknown format '{format}'. Use text, json or sarif.");
                        }

                        break;
                    case "-o" or "--output":
                        output = Next();
                        break;
                    case "-c" or "--config":
                        configPath = Next();
                        break;
                    case "--lang":
                        lang = Next().ToLowerInvariant() == "tr" ? "tr" : "en";
                        break;
                    case "--no-color":
                        color = false;
                        break;
                    case "--fail-on":
                        var value = Next();
                        if (!KvkkLintConfig.TryParseSeverity(value, out failOn))
                        {
                            throw new ArgumentException($"Unknown --fail-on level '{value}'. Use error, warning, info or none.");
                        }

                        break;
                    default:
                        if (arg.StartsWith('-'))
                        {
                            throw new ArgumentException($"Unknown option '{arg}'.");
                        }

                        if (path is not null)
                        {
                            throw new ArgumentException("Only one path can be scanned at a time.");
                        }

                        path = arg;
                        break;
                }
            }
            catch (ArgumentException ex)
            {
                stderr.WriteLine(ex.Message);
                return UsageError;
            }
        }

        path ??= ".";

        ScanResult result;
        try
        {
            var config = configPath is null ? null : KvkkLintConfig.Load(configPath);
            result = KvkkScanner.ScanPath(path, config);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or System.Text.Json.JsonException)
        {
            stderr.WriteLine($"kvkklint: {ex.Message}");
            return UsageError;
        }

        if (output is not null)
        {
            using (var file = new StreamWriter(output, append: false, new System.Text.UTF8Encoding(false)))
            {
                Write(result, format, file, color: false, lang);
            }

            stdout.WriteLine($"kvkklint: {result.Findings.Count} finding(s) in {result.FilesScanned} file(s), report written to {output}");
        }
        else
        {
            Write(result, format, stdout, color, lang);
        }

        return result.HasFindingsAtOrAbove(failOn) ? FindingsFound : Ok;
    }

    private static void Write(ScanResult result, string format, TextWriter writer, bool color, string lang)
    {
        switch (format)
        {
            case "json":
                writer.WriteLine(JsonReporter.Render(result));
                break;
            case "sarif":
                writer.WriteLine(SarifReporter.Render(result, lang));
                break;
            default:
                TextReporter.Write(result, writer, color, lang);
                break;
        }
    }
}
