using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace KvkkLint.Core.Parsing;

/// <summary>Parses HTML, Razor, JSX/TSX and Vue files into <see cref="ParsedFile"/>.</summary>
public static class TemplateParser
{
    private static readonly string[] IdentifierAttributes =
    [
        "name", "id", "placeholder", "aria-label", "title", "label", "autocomplete", "asp-for", "v-model", "v-model.trim",
        "@bind-value", "@bind", "formcontrolname", "ng-model", "[(ngmodel)]", "x-model", "wire:model", "data-label",
        ":label", "data-field",
    ];

    private static readonly HashSet<string> IgnoredInputTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "hidden", "submit", "button", "reset", "image",
    };

    private static readonly Dictionary<string, FileKind> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = FileKind.Html,
        [".htm"] = FileKind.Html,
        [".cshtml"] = FileKind.Razor,
        [".razor"] = FileKind.Razor,
        [".jsx"] = FileKind.Jsx,
        [".tsx"] = FileKind.Jsx,
        [".vue"] = FileKind.Vue,
    };

    public static IReadOnlyCollection<string> SupportedExtensions => Extensions.Keys;

    public static bool TryGetKind(string path, out FileKind kind) =>
        Extensions.TryGetValue(System.IO.Path.GetExtension(path), out kind);

    public static FileKind KindFromName(string? fileTypeOrName)
    {
        if (string.IsNullOrWhiteSpace(fileTypeOrName))
        {
            return FileKind.Html;
        }

        var value = fileTypeOrName.Trim();
        if (!value.Contains('.'))
        {
            value = "." + value;
        }

        if (TryGetKind(value, out var kind))
        {
            return kind;
        }

        return value.ToLowerInvariant() switch
        {
            ".razor" or ".blazor" => FileKind.Razor,
            ".react" or ".js" or ".ts" => FileKind.Jsx,
            _ => FileKind.Html,
        };
    }

    public static ParsedFile Parse(string text, string path, FileKind kind)
    {
        var prepared = TemplatePreprocessor.Prepare(text, kind);
        var parser = new HtmlParser(new HtmlParserOptions { IsKeepingSourceReferences = true });
        var document = parser.ParseDocument(prepared);
        var strictHtml = kind == FileKind.Html;

        var forms = document.QuerySelectorAll("form")
            .Select(f => BuildForm(document, f, strictHtml))
            .ToList();

        var scripts = document.QuerySelectorAll("script")
            .Select(s => new ScriptInfo
            {
                Element = s,
                Line = LineOf(s),
                Column = ColumnOf(s),
                Src = s.GetAttribute("src") ?? string.Empty,
                Type = s.GetAttribute("type") ?? string.Empty,
                Body = s.TextContent + " " + string.Join(' ', s.Attributes.Select(a => a.Value)),
                IsComponentCode = kind == FileKind.Vue && s.Closest("vue-template") is null,
            })
            .ToList();

        return new ParsedFile { Path = path, Kind = kind, Text = text, Forms = forms, Scripts = scripts };
    }

    internal static int LineOf(IElement e) => e.SourceReference?.Position.Line ?? 1;

    internal static int ColumnOf(IElement e) => e.SourceReference?.Position.Column ?? 1;

    private static FormInfo BuildForm(IDocument document, IElement form, bool strictHtml)
    {
        var controls = form.QuerySelectorAll("input, select, textarea")
            .Where(c => !IgnoredInputTypes.Contains(c.GetAttribute("type") ?? string.Empty))
            .Select(c => BuildField(document, c, strictHtml))
            .ToList();

        var links = CollectLinks(form);
        var parent = form.ParentElement;
        if (parent is not null && parent.LocalName is not ("body" or "html" or "head"))
        {
            // Small print often sits right under the form ("Formu göndererek ... Aydınlatma Metni").
            links.AddRange(CollectLinks(parent).Where(l => !links.Contains(l)));
        }

        return new FormInfo
        {
            Element = form,
            Line = LineOf(form),
            Column = ColumnOf(form),
            Action = form.GetAttribute("action") ?? form.GetAttribute("asp-action") ?? string.Empty,
            Fields = controls,
            Links = links,
        };
    }

    private static List<LinkInfo> CollectLinks(IElement scope) =>
        scope.QuerySelectorAll("a, link")
            .Select(a => new LinkInfo(
                a.GetAttribute("href") ?? a.GetAttribute(":href") ?? a.GetAttribute("to") ?? a.GetAttribute(":to")
                    ?? a.GetAttribute("asp-page") ?? a.GetAttribute("asp-action") ?? a.GetAttribute("routerlink") ?? string.Empty,
                a.TextContent.Trim(),
                LineOf(a)))
            .ToList();

    private static FieldInfo BuildField(IDocument document, IElement control, bool strictHtml)
    {
        var tag = control.LocalName;
        var type = (control.GetAttribute("type") ?? (tag == "input" ? "text" : tag)).Trim().ToLowerInvariant();
        var isCheckbox = type is "checkbox";
        var label = FindLabel(document, control);

        var identifiers = string.Join(' ', IdentifierAttributes
            .Select(a => control.GetAttribute(a))
            .Where(v => !string.IsNullOrWhiteSpace(v)));
        var descriptor = $"{identifiers} {label}";
        var tokens = Text.Tokens(descriptor);

        var consent = ConsentTopics.None;
        if (isCheckbox)
        {
            consent = ClassifyConsent(tokens);
        }

        var personal = PersonalDataKind.None;
        if (!isCheckbox && type != "radio")
        {
            personal = type switch
            {
                "email" => PersonalDataKind.Email,
                "tel" => PersonalDataKind.Phone,
                _ => Vocabulary.ClassifyPersonal(tokens),
            };
        }

        var special = consent == ConsentTopics.None ? Vocabulary.ClassifySpecial(tokens) : SpecialCategory.None;

        return new FieldInfo
        {
            Element = control,
            Type = type,
            Line = LineOf(control),
            Column = ColumnOf(control),
            Label = label,
            Descriptor = descriptor.Trim(),
            IsCheckbox = isCheckbox,
            IsChecked = IsTruthyAttribute(control, strictHtml, "checked", "defaultchecked", ":checked", "v-bind:checked", "[checked]"),
            IsRequired = IsTruthyAttribute(control, strictHtml, "required", ":required", "v-bind:required", "[required]")
                || string.Equals(control.GetAttribute("aria-required"), "true", StringComparison.OrdinalIgnoreCase),
            Personal = personal,
            Special = special,
            Consent = consent,
        };
    }

    internal static ConsentTopics ClassifyConsent(IReadOnlyList<string> tokens)
    {
        var topics = ConsentTopics.None;
        if (Vocabulary.NoticeAcknowledgement.Matches(tokens))
        {
            topics |= ConsentTopics.PrivacyNotice;
        }

        if (Vocabulary.ExplicitConsent.Matches(tokens))
        {
            topics |= ConsentTopics.ExplicitConsent;
        }

        if (Vocabulary.Commercial.Matches(tokens))
        {
            topics |= ConsentTopics.Commercial;
        }

        if (Vocabulary.Terms.Matches(tokens))
        {
            topics |= ConsentTopics.Terms;
        }

        if (topics == ConsentTopics.None && Vocabulary.GenericConsent.Matches(tokens))
        {
            topics |= ConsentTopics.Generic;
        }

        if (topics != ConsentTopics.None && Vocabulary.ClassifySpecial(tokens) != SpecialCategory.None)
        {
            topics |= ConsentTopics.SpecialData;
        }

        if (topics != ConsentTopics.None && tokens.Count > 1 && Vocabulary.SpecialDataPhrase.Matches(tokens))
        {
            topics |= ConsentTopics.SpecialData;
        }

        return topics;
    }

    private static bool IsTruthyAttribute(IElement e, bool strictHtml, params string[] names)
    {
        foreach (var name in names)
        {
            var value = e.GetAttribute(name);
            if (value is null)
            {
                continue;
            }

            var v = value.Trim().ToLowerInvariant();
            if (!strictHtml || name.StartsWith(':') || name.StartsWith('['))
            {
                if (v is "false" or "@false" or "0" or "null" or "undefined")
                {
                    continue;
                }
            }

            return true;
        }

        return false;
    }

    /// <summary>Text right after a bare checkbox (<c>&lt;input type=checkbox&gt; I agree</c>), up to the next control or block.</summary>
    private static string TrailingInlineText(IElement control)
    {
        var sb = new System.Text.StringBuilder();
        for (var node = control.NextSibling; node is not null && sb.Length < 300; node = node.NextSibling)
        {
            if (node is IElement el)
            {
                if (el.LocalName is "input" or "select" or "textarea" or "button" or "br" or "div" or "p" or "form" or "fieldset" or "li")
                {
                    break;
                }
            }

            sb.Append(node.TextContent).Append(' ');
        }

        return sb.ToString();
    }

    private static string FindLabel(IDocument document, IElement control)
    {
        var parts = new List<string>();
        var id = control.GetAttribute("id");
        if (!string.IsNullOrEmpty(id))
        {
            foreach (var label in document.QuerySelectorAll("label"))
            {
                var target = label.GetAttribute("for") ?? label.GetAttribute("htmlfor");
                if (string.Equals(target, id, StringComparison.Ordinal))
                {
                    parts.Add(label.TextContent);
                }
            }
        }

        var wrapping = control.Closest("label");
        if (wrapping is not null)
        {
            parts.Add(wrapping.TextContent);
        }

        var labelledBy = control.GetAttribute("aria-labelledby") ?? control.GetAttribute("aria-describedby");
        if (!string.IsNullOrWhiteSpace(labelledBy))
        {
            foreach (var refId in labelledBy.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var target = document.GetElementById(refId);
                if (target is not null)
                {
                    parts.Add(target.TextContent);
                }
            }
        }

        if (parts.Count == 0 && control.ParentElement is { } parent && parent.LocalName != "form"
            && parent.QuerySelectorAll("input, select, textarea").Length == 1)
        {
            parts.Add(parent.TextContent);
        }

        if (parts.Count == 0 && control.GetAttribute("type") is { } t && t.Equals("checkbox", StringComparison.OrdinalIgnoreCase))
        {
            parts.Add(TrailingInlineText(control));
        }

        return string.Join(' ', parts.Select(p => string.Join(' ', p.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))));
    }
}
