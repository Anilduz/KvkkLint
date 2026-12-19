using AngleSharp.Dom;

namespace KvkkLint.Core.Parsing;

/// <summary>What a consent checkbox's label talks about. A single box can say several things.</summary>
[Flags]
public enum ConsentTopics
{
    None = 0,
    PrivacyNotice = 1,
    ExplicitConsent = 2,
    Commercial = 4,
    Terms = 8,
    Generic = 16,
    SpecialData = 32,
}

/// <summary>One input, select or textarea inside a form.</summary>
public sealed class FieldInfo
{
    public required IElement Element { get; init; }
    public required string Type { get; init; }
    public required int Line { get; init; }
    public required int Column { get; init; }
    public required string Label { get; init; }
    public required string Descriptor { get; init; }
    public required bool IsCheckbox { get; init; }
    public required bool IsChecked { get; init; }
    public required bool IsRequired { get; init; }
    public required PersonalDataKind Personal { get; init; }
    public required SpecialCategory Special { get; init; }
    public required ConsentTopics Consent { get; init; }

    /// <summary>A checkbox whose label reads like a consent, acknowledgement or opt-in.</summary>
    public bool IsConsentBox => IsCheckbox && Consent != ConsentTopics.None;

    public bool CollectsPersonalData => !IsConsentBox && (Personal != PersonalDataKind.None || Special != SpecialCategory.None);
}

/// <summary>A link that appears inside (or right next to) a form.</summary>
public sealed record LinkInfo(string Href, string Text, int Line);

public sealed class FormInfo
{
    public required IElement Element { get; init; }
    public required int Line { get; init; }
    public required int Column { get; init; }
    public required string Action { get; init; }
    public required IReadOnlyList<FieldInfo> Fields { get; init; }
    public required IReadOnlyList<LinkInfo> Links { get; init; }

    public bool CollectsPersonalData => Fields.Any(f => f.CollectsPersonalData);

    public IEnumerable<FieldInfo> ConsentBoxes => Fields.Where(f => f.IsConsentBox);
}

public sealed class ScriptInfo
{
    public required IElement Element { get; init; }
    public required int Line { get; init; }
    public required int Column { get; init; }
    public required string Src { get; init; }
    public required string Body { get; init; }
    public required string Type { get; init; }

    /// <summary>A top-level &lt;script&gt; block of a Vue single-file component (component code, not page markup).</summary>
    public required bool IsComponentCode { get; init; }
}

/// <summary>The structured view of one source file that rules work on.</summary>
public sealed class ParsedFile
{
    public required string Path { get; init; }
    public required FileKind Kind { get; init; }
    public required string Text { get; init; }
    public required IReadOnlyList<FormInfo> Forms { get; init; }
    public required IReadOnlyList<ScriptInfo> Scripts { get; init; }
}
