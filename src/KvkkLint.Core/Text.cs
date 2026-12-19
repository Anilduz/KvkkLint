using System.Text;
using System.Text.RegularExpressions;

namespace KvkkLint.Core;

/// <summary>
/// Folds Turkish and English text into a comparable token list: lower case, no diacritics
/// (ı/İ → i, ş → s, ğ → g, ü → u, ö → o, ç → c), camelCase and snake_case split apart.
/// </summary>
internal static partial class Text
{
    [GeneratedRegex("(?<=[a-zçğıöşü0-9])(?=[A-ZÇĞİÖŞÜ])|(?<=[A-ZÇĞİÖŞÜ])(?=[A-ZÇĞİÖŞÜ][a-zçğıöşü])")]
    private static partial Regex CamelBoundary();

    public static string Fold(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var split = CamelBoundary().Replace(input, " ");
        var sb = new StringBuilder(split.Length);
        foreach (var ch in split)
        {
            var c = ch switch
            {
                'İ' or 'I' or 'ı' or 'î' or 'Î' => 'i',
                'Ş' or 'ş' => 's',
                'Ğ' or 'ğ' => 'g',
                'Ü' or 'ü' or 'û' or 'Û' => 'u',
                'Ö' or 'ö' => 'o',
                'Ç' or 'ç' => 'c',
                'â' or 'Â' => 'a',
                _ => char.ToLowerInvariant(ch),
            };
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                sb.Append(c);
            }
            else if (char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                // drop combining marks (e.g. the dot left over from some İ lowercasings)
            }
            else
            {
                sb.Append(' ');
            }
        }

        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public static string[] Tokens(string? input) =>
        Fold(input).Split(' ', StringSplitOptions.RemoveEmptyEntries);
}

/// <summary>
/// A small keyword matcher. Each pattern is a space-separated sequence of words that must
/// appear as consecutive tokens. A word ending in <c>*</c> matches any token that starts with it
/// (so Turkish suffixes such as <c>adres*</c> → adresiniz work); other words must match exactly.
/// </summary>
internal sealed class KeywordSet
{
    private readonly string[][] _patterns;

    public KeywordSet(params string[] patterns)
    {
        _patterns = patterns.Select(p => p.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToArray();
    }

    public bool Matches(IReadOnlyList<string> tokens)
    {
        foreach (var pattern in _patterns)
        {
            for (var i = 0; i + pattern.Length <= tokens.Count; i++)
            {
                var ok = true;
                for (var j = 0; j < pattern.Length && ok; j++)
                {
                    var word = pattern[j];
                    var token = tokens[i + j];
                    ok = word.EndsWith('*')
                        ? token.StartsWith(word.AsSpan(0, word.Length - 1), StringComparison.Ordinal)
                        : token == word;
                }

                if (ok)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public bool Matches(string text) => Matches(Text.Tokens(text));
}
