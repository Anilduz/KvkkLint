using System.Text.RegularExpressions;

namespace KvkkLint.Core;

/// <summary>
/// Inline suppressions, written in any comment syntax the file supports:
/// <c>kvkklint-disable-next-line KVKK001 KVKK006</c>, <c>kvkklint-disable-line</c> and
/// <c>kvkklint-disable-file</c>. Without rule ids every rule is suppressed.
/// </summary>
internal sealed partial class Suppressions
{
    private readonly Dictionary<int, HashSet<string>?> _lines = [];
    private HashSet<string>? _fileRules;
    private bool _fileAll;

    [GeneratedRegex(@"kvkklint-disable(?<kind>-next-line|-line|-file)\b(?<ids>[^\n]*)", RegexOptions.IgnoreCase)]
    private static partial Regex Directive();

    [GeneratedRegex(@"KVKK\d{3}", RegexOptions.IgnoreCase)]
    private static partial Regex RuleId();

    public static Suppressions Parse(string text)
    {
        var result = new Suppressions();
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            foreach (Match m in Directive().Matches(lines[i]))
            {
                var ids = RuleId().Matches(m.Groups["ids"].Value).Select(x => x.Value.ToUpperInvariant()).ToHashSet();
                var set = ids.Count == 0 ? null : ids;
                switch (m.Groups["kind"].Value.ToLowerInvariant())
                {
                    case "-next-line":
                        result.Add(i + 2, set);
                        break;
                    case "-line":
                        result.Add(i + 1, set);
                        break;
                    default:
                        if (set is null)
                        {
                            result._fileAll = true;
                        }
                        else
                        {
                            (result._fileRules ??= []).UnionWith(set);
                        }

                        break;
                }
            }
        }

        return result;
    }

    private void Add(int line, HashSet<string>? ids)
    {
        if (_lines.TryGetValue(line, out var existing))
        {
            if (existing is null || ids is null)
            {
                _lines[line] = null;
            }
            else
            {
                existing.UnionWith(ids);
            }
        }
        else
        {
            _lines[line] = ids;
        }
    }

    public bool IsSuppressed(string ruleId, int line)
    {
        if (_fileAll || (_fileRules?.Contains(ruleId) ?? false))
        {
            return true;
        }

        return _lines.TryGetValue(line, out var ids) && (ids is null || ids.Contains(ruleId));
    }
}
