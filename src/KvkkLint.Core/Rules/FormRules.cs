using AngleSharp.Dom;
using KvkkLint.Core.Parsing;

namespace KvkkLint.Core.Rules;

/// <summary>KVKK001: a form that collects personal data has no link to an aydınlatma metni.</summary>
public sealed class MissingPrivacyNoticeRule : IRule
{
    public RuleDescriptor Descriptor { get; } = new(
        "KVKK001", "MissingPrivacyNotice",
        "Form collecting personal data has no privacy notice link",
        "Kişisel veri toplayan formda aydınlatma metni bağlantısı yok",
        Severity.Error,
        "A form that collects personal data must let the person reach the aydınlatma metni (KVKK art. 10) at the point of collection.");

    public IEnumerable<RuleHit> Analyze(ParsedFile file)
    {
        foreach (var form in file.Forms.Where(f => f.CollectsPersonalData))
        {
            var hasNotice = form.Links.Any(l => Vocabulary.PrivacyNoticeLink.Matches($"{l.Href} {l.Text}"));
            if (hasNotice || IsLoginForm(form))
            {
                continue;
            }

            var kinds = form.Fields.Where(f => f.CollectsPersonalData && f.Personal != PersonalDataKind.None)
                .Select(f => f.Personal).Distinct().ToList();
            var en = kinds.Count > 0 ? string.Join(", ", kinds.Select(Names.En)) : "personal data";
            var tr = kinds.Count > 0 ? string.Join(", ", kinds.Select(Names.Tr)) : "kişisel veri";
            yield return new RuleHit(form.Line, form.Column,
                $"Form collects personal data ({en}) but has no link to an aydınlatma metni / privacy notice.",
                $"Form kişisel veri topluyor ({tr}) ancak aydınlatma metnine bağlantı içermiyor.");
        }
    }

    /// <summary>A sign-in form (one identifier plus a password) collects nothing new; the notice belongs on sign-up.</summary>
    private static bool IsLoginForm(FormInfo form) =>
        form.Fields.Any(f => f.Type == "password") && form.Fields.Count(f => f.CollectsPersonalData) <= 1;
}

/// <summary>KVKK002: a consent checkbox is ticked by default.</summary>
public sealed class PreCheckedConsentRule : IRule
{
    public RuleDescriptor Descriptor { get; } = new(
        "KVKK002", "PreCheckedConsent",
        "Consent checkbox is pre-checked",
        "Onay kutusu önceden işaretlenmiş",
        Severity.Error,
        "Consent must be a free, informed and affirmative act. A box that is already ticked does not record a decision by the person.");

    public IEnumerable<RuleHit> Analyze(ParsedFile file)
    {
        // Commercial-message boxes are reported by KVKK004 instead, so one problem is reported once.
        foreach (var box in file.Forms.SelectMany(f => f.ConsentBoxes))
        {
            if (box.IsChecked && !box.Consent.HasFlag(ConsentTopics.Commercial))
            {
                yield return new RuleHit(box.Line, box.Column,
                    "Consent checkbox is pre-checked. Consent must be given by the person actively ticking the box.",
                    "Onay kutusu önceden işaretlenmiş. Rıza, kişinin kutuyu kendisinin işaretlemesiyle alınmalıdır.");
            }
        }
    }
}

/// <summary>KVKK003: açık rıza bundled with the aydınlatma acknowledgement, or made a condition of submitting.</summary>
public sealed class BundledExplicitConsentRule : IRule
{
    public RuleDescriptor Descriptor { get; } = new(
        "KVKK003", "BundledExplicitConsent",
        "Explicit consent bundled with the notice or made mandatory",
        "Açık rıza aydınlatma ile birleştirilmiş veya zorunlu tutulmuş",
        Severity.Error,
        "Açık rıza must be separate from the aydınlatma acknowledgement and from contract terms, and must not be a precondition for using the service.");

    public IEnumerable<RuleHit> Analyze(ParsedFile file)
    {
        foreach (var box in file.Forms.SelectMany(f => f.ConsentBoxes))
        {
            if (!box.Consent.HasFlag(ConsentTopics.ExplicitConsent))
            {
                continue;
            }

            if (box.Consent.HasFlag(ConsentTopics.PrivacyNotice) || box.Consent.HasFlag(ConsentTopics.Terms))
            {
                yield return new RuleHit(box.Line, box.Column,
                    "One checkbox both acknowledges the privacy notice/terms and gives açık rıza. Use separate checkboxes and separate texts.",
                    "Tek bir kutu hem aydınlatma metnini/sözleşmeyi onaylatıyor hem açık rıza alıyor. Ayrı kutular ve ayrı metinler kullanın.");
            }
            else if (box.IsRequired)
            {
                yield return new RuleHit(box.Line, box.Column,
                    "Açık rıza checkbox is required to submit the form. Explicit consent must not be a condition of the service.",
                    "Açık rıza kutusu formu göndermek için zorunlu tutulmuş. Açık rıza hizmetin ön koşulu yapılamaz.");
            }
        }
    }
}

/// <summary>KVKK004: commercial electronic message (İYS) consent bundled with another consent, pre-checked or required.</summary>
public sealed class CommercialMessageConsentRule : IRule
{
    public RuleDescriptor Descriptor { get; } = new(
        "KVKK004", "CommercialMessageConsent",
        "Commercial message consent is bundled, pre-checked or required",
        "Ticari elektronik ileti onayı birleştirilmiş, önceden işaretli veya zorunlu",
        Severity.Error,
        "Consent for commercial electronic messages (Law No. 6563, İYS) must be a separate, optional, unticked choice.");

    public IEnumerable<RuleHit> Analyze(ParsedFile file)
    {
        foreach (var box in file.Forms.SelectMany(f => f.ConsentBoxes).Where(b => b.Consent.HasFlag(ConsentTopics.Commercial)))
        {
            if (box.Consent.HasFlag(ConsentTopics.PrivacyNotice) || box.Consent.HasFlag(ConsentTopics.Terms) || box.Consent.HasFlag(ConsentTopics.SpecialData))
            {
                yield return new RuleHit(box.Line, box.Column,
                    "Commercial message (campaign/newsletter/İYS) consent is combined with another approval in one checkbox.",
                    "Ticari elektronik ileti (kampanya/bülten/İYS) onayı tek kutuda başka bir onayla birleştirilmiş.");
            }
            else if (box.IsChecked)
            {
                yield return new RuleHit(box.Line, box.Column,
                    "Commercial message consent checkbox is pre-checked.",
                    "Ticari elektronik ileti onay kutusu önceden işaretlenmiş.");
            }
            else if (box.IsRequired)
            {
                yield return new RuleHit(box.Line, box.Column,
                    "Commercial message consent is required to submit the form; it must be optional.",
                    "Ticari elektronik ileti onayı formu göndermek için zorunlu tutulmuş; isteğe bağlı olmalıdır.");
            }
        }
    }
}

/// <summary>KVKK005: special-category data collected without a separate explicit consent.</summary>
public sealed class SpecialCategoryWithoutConsentRule : IRule
{
    public RuleDescriptor Descriptor { get; } = new(
        "KVKK005", "SpecialCategoryWithoutConsent",
        "Special-category data collected without separate explicit consent",
        "Özel nitelikli kişisel veri ayrı açık rıza alınmadan toplanıyor",
        Severity.Error,
        "Health, religion, biometric and other article 6 data need a specific legal basis; on a public form that usually means a separate açık rıza that names the data.");

    public IEnumerable<RuleHit> Analyze(ParsedFile file)
    {
        foreach (var form in file.Forms)
        {
            var special = form.Fields.Where(f => !f.IsConsentBox && f.Special != SpecialCategory.None).ToList();
            if (special.Count == 0)
            {
                continue;
            }

            var hasConsent = form.ConsentBoxes.Any(b =>
                b.Consent.HasFlag(ConsentTopics.ExplicitConsent) && b.Consent.HasFlag(ConsentTopics.SpecialData));
            if (hasConsent)
            {
                continue;
            }

            var categories = special.Select(f => f.Special).Distinct().ToList();
            var first = special[0];
            yield return new RuleHit(first.Line, first.Column,
                $"Form collects special-category data ({string.Join(", ", categories.Select(Names.En))}) without a separate açık rıza checkbox that names it.",
                $"Form özel nitelikli kişisel veri ({string.Join(", ", categories.Select(Names.Tr))}) topluyor ancak bu veriyi anan ayrı bir açık rıza kutusu yok.");
        }
    }
}

/// <summary>KVKK006: TC kimlik no asked without a stated purpose.</summary>
public sealed class NationalIdWithoutPurposeRule : IRule
{
    public RuleDescriptor Descriptor { get; } = new(
        "KVKK006", "NationalIdWithoutPurpose",
        "TC kimlik no field has no stated purpose nearby",
        "TC kimlik no alanının yanında toplama amacı belirtilmemiş",
        Severity.Warning,
        "Data minimisation: if the national ID number is really needed, say why next to the field (e-Arşiv invoice, legal obligation...).");

    public IEnumerable<RuleHit> Analyze(ParsedFile file)
    {
        foreach (var field in file.Forms.SelectMany(f => f.Fields).Where(f => f.Personal == PersonalDataKind.NationalId))
        {
            if (Vocabulary.Purpose.Matches(NearbyText(field)))
            {
                continue;
            }

            yield return new RuleHit(field.Line, field.Column,
                "TC kimlik no is requested without saying why. Ask only if necessary and state the purpose next to the field.",
                "TC kimlik no amacı belirtilmeden isteniyor. Gerçekten gerekliyse amacını alanın yanında belirtin.");
        }
    }

    private static string NearbyText(FieldInfo field)
    {
        var parts = new List<string> { field.Descriptor };
        var container = field.Element.ParentElement;
        if (container?.LocalName == "label")
        {
            container = container.ParentElement;
        }

        if (container is not null && container.LocalName != "form")
        {
            parts.Add(container.TextContent);
        }

        var sibling = field.Element.NextElementSibling;
        for (var i = 0; i < 2 && sibling is not null; i++, sibling = sibling.NextElementSibling)
        {
            parts.Add(sibling.TextContent);
        }

        return string.Join(' ', parts);
    }
}

/// <summary>KVKK008: personal data posted over plain HTTP.</summary>
public sealed class InsecureFormActionRule : IRule
{
    public RuleDescriptor Descriptor { get; } = new(
        "KVKK008", "InsecureFormAction",
        "Form posts personal data over plain http://",
        "Form kişisel veriyi şifresiz http:// üzerinden gönderiyor",
        Severity.Error,
        "KVKK art. 12 requires appropriate technical measures; sending personal data unencrypted is not one.");

    public IEnumerable<RuleHit> Analyze(ParsedFile file)
    {
        foreach (var form in file.Forms.Where(f => f.CollectsPersonalData))
        {
            var action = form.Action.Trim();
            if (!action.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var host = action[7..].Split('/', ':', '?')[0].ToLowerInvariant();
            if (host is "localhost" or "127.0.0.1" or "[::1]" || host.EndsWith(".localhost", StringComparison.Ordinal))
            {
                continue;
            }

            yield return new RuleHit(form.Line, form.Column,
                $"Form sends personal data to an unencrypted http:// address ({action}). Use https://.",
                $"Form kişisel veriyi şifrelenmemiş bir http:// adresine gönderiyor ({action}). https:// kullanın.");
        }
    }
}
