using System.Text;
using System.Text.RegularExpressions;

namespace KvkkLint.Core.Parsing;

/// <summary>
/// Turns Razor, JSX/TSX and Vue templates into something an HTML5 parser can digest without
/// losing line numbers. This is deliberately a tolerant, regex-and-scanner approach rather than
/// a real compiler front end:
/// <list type="bullet">
/// <item>JSX attribute expressions (<c>checked={true}</c>, <c>href={"/kvkk"}</c>) become quoted attributes.</item>
/// <item>react-hook-form spreads (<c>{...register("email", { required: true })}</c>) become <c>name="email" required</c>.</item>
/// <item>Self-closing component tags (<c>&lt;Textarea /&gt;</c>) are expanded so the HTML parser does not swallow the rest of the file.</item>
/// <item>Well-known form components (Blazor <c>EditForm</c>/<c>InputText</c>, Formik <c>Field</c>, Vuetify, Element, Next <c>Link</c>...) are mapped to plain elements.</item>
/// </list>
/// Every newline in the input is kept so that element line numbers match the original file.
/// </summary>
internal static partial class TemplatePreprocessor
{
    private static readonly HashSet<string> VoidElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "source", "track", "wbr",
    };

    /// <summary>Component tags rewritten to plain HTML. Keys are case-sensitive for JSX (Link vs link).</summary>
    private static readonly Dictionary<string, string> JsxTags = new(StringComparer.Ordinal)
    {
        ["Link"] = "a",
        ["NextLink"] = "a",
        ["RouterLink"] = "a",
        ["Field"] = "input",
        ["TextField"] = "input",
        ["Checkbox"] = "input type=\"checkbox\"",
        ["Switch"] = "input type=\"checkbox\"",
    };

    private static readonly Dictionary<string, string> VueTags = new(StringComparer.OrdinalIgnoreCase)
    {
        ["template"] = "vue-template",
        ["router-link"] = "a",
        ["RouterLink"] = "a",
        ["nuxt-link"] = "a",
        ["NuxtLink"] = "a",
        ["v-form"] = "form",
        ["el-form"] = "form",
        ["b-form"] = "form",
        ["v-text-field"] = "input",
        ["el-input"] = "input",
        ["b-form-input"] = "input",
        ["v-checkbox"] = "input type=\"checkbox\"",
        ["el-checkbox"] = "input type=\"checkbox\"",
        ["b-form-checkbox"] = "input type=\"checkbox\"",
        ["Checkbox"] = "input type=\"checkbox\"",
    };

    private static readonly Dictionary<string, string> RazorTags = new(StringComparer.Ordinal)
    {
        ["EditForm"] = "form",
        ["InputText"] = "input type=\"text\"",
        ["InputNumber"] = "input type=\"number\"",
        ["InputDate"] = "input type=\"date\"",
        ["InputCheckbox"] = "input type=\"checkbox\"",
        ["InputTextArea"] = "textarea",
        ["InputSelect"] = "select",
        ["InputFile"] = "input type=\"file\"",
    };

    [GeneratedRegex(@"@\*.*?\*@", RegexOptions.Singleline)]
    private static partial Regex RazorComment();

    [GeneratedRegex(@"\bregister\s*\(\s*[""'`]([^""'`]+)[""'`]\s*(,(?<opts>.*))?\)", RegexOptions.Singleline)]
    private static partial Regex RegisterCall();

    [GeneratedRegex(@"\brequired\s*:\s*(true|[""'`])", RegexOptions.Singleline)]
    private static partial Regex RequiredOption();

    public static string Prepare(string text, FileKind kind) => kind switch
    {
        FileKind.Html => text,
        FileKind.Razor => RewriteTags(KeepNewlines(RazorComment(), text), RazorTags, jsxExpressions: false),
        FileKind.Jsx => RewriteTags(text, JsxTags, jsxExpressions: true),
        FileKind.Vue => RewriteTags(text, VueTags, jsxExpressions: false),
        _ => text,
    };

    private static string KeepNewlines(Regex regex, string text) =>
        regex.Replace(text, m => new string('\n', m.Value.Count(c => c == '\n')));

    private static string RewriteTags(string text, Dictionary<string, string> tagMap, bool jsxExpressions)
    {
        var sb = new StringBuilder(text.Length + 256);
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '<' && i + 1 < text.Length && (char.IsLetter(text[i + 1]) || text[i + 1] == '/'))
            {
                var closing = text[i + 1] == '/';
                var nameStart = i + (closing ? 2 : 1);
                var nameEnd = nameStart;
                while (nameEnd < text.Length && (char.IsLetterOrDigit(text[nameEnd]) || text[nameEnd] is '-' or '_' or '.' or ':'))
                {
                    nameEnd++;
                }

                if (nameEnd == nameStart)
                {
                    sb.Append(c);
                    i++;
                    continue;
                }

                var name = text[nameStart..nameEnd];
                var mapped = tagMap.TryGetValue(name, out var m) ? m : name;
                var mappedName = mapped.Split(' ')[0];

                if (closing)
                {
                    sb.Append("</").Append(mappedName);
                    i = nameEnd;
                    continue;
                }

                // Never rewrite the inside of script/style; we only want the tag itself.
                sb.Append('<').Append(mapped);
                i = ScanTagBody(text, nameEnd, sb, jsxExpressions, mappedName);
                continue;
            }

            sb.Append(c);
            i++;
        }

        return sb.ToString();
    }

    /// <summary>Copies attributes up to the closing '>' and returns the index after it.</summary>
    private static int ScanTagBody(string text, int i, StringBuilder sb, bool jsx, string tagName)
    {
        var pendingNewlines = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c is '"' or '\'')
            {
                var end = text.IndexOf(c, i + 1);
                if (end < 0)
                {
                    end = text.Length - 1;
                }

                sb.Append(text, i, end - i + 1);
                i = end + 1;
                continue;
            }

            if (jsx && c == '{')
            {
                var end = MatchBrace(text, i);
                var expr = text[(i + 1)..end];
                pendingNewlines += expr.Count(ch => ch == '\n');
                var isValue = TrimEndOf(sb) == '=';
                if (isValue)
                {
                    sb.Append('"').Append(ExpressionToValue(expr)).Append('"');
                }
                else
                {
                    sb.Append(' ').Append(SpreadToAttributes(expr)).Append(' ');
                }

                i = end + 1;
                continue;
            }

            if (c == '/' && i + 1 < text.Length && text[i + 1] == '>')
            {
                sb.Append('>');
                if (!VoidElements.Contains(tagName))
                {
                    sb.Append("</").Append(tagName).Append('>');
                }

                sb.Append('\n', pendingNewlines);
                return i + 2;
            }

            if (c == '>')
            {
                sb.Append('>');
                sb.Append('\n', pendingNewlines);
                return i + 1;
            }

            sb.Append(c);
            i++;
        }

        return i;
    }

    private static char TrimEndOf(StringBuilder sb)
    {
        for (var k = sb.Length - 1; k >= 0; k--)
        {
            if (!char.IsWhiteSpace(sb[k]))
            {
                return sb[k];
            }
        }

        return '\0';
    }

    /// <summary>Finds the '}' that closes the '{' at <paramref name="open"/>, skipping strings and template literals.</summary>
    private static int MatchBrace(string text, int open)
    {
        var depth = 0;
        for (var k = open; k < text.Length; k++)
        {
            var c = text[k];
            if (c is '"' or '\'' or '`')
            {
                var close = k + 1;
                while (close < text.Length && text[close] != c)
                {
                    if (text[close] == '\\')
                    {
                        close++;
                    }

                    close++;
                }

                k = Math.Min(close, text.Length - 1);
                continue;
            }

            if (c == '{')
            {
                depth++;
            }
            else if (c == '}' && --depth == 0)
            {
                return k;
            }
        }

        return text.Length - 1;
    }

    private static string ExpressionToValue(string expr)
    {
        var e = expr.Trim();
        if (e.Length >= 2 && e[0] is '"' or '\'' or '`' && e[^1] == e[0] && !e.Contains("${", StringComparison.Ordinal))
        {
            e = e[1..^1];
        }

        return e.Replace('"', '\'').Replace('\n', ' ').Replace('\r', ' ');
    }

    private static string SpreadToAttributes(string expr)
    {
        var match = RegisterCall().Match(expr);
        if (!match.Success)
        {
            return string.Empty;
        }

        var attrs = $"name=\"{match.Groups[1].Value}\"";
        var opts = match.Groups["opts"];
        if (opts.Success && RequiredOption().IsMatch(opts.Value))
        {
            attrs += " required";
        }

        return attrs;
    }
}
