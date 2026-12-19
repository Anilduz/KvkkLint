using KvkkLint.Core.Parsing;

namespace KvkkLint.Core.Rules;

/// <summary>Static metadata for a rule, used by reporters and documentation.</summary>
public sealed record RuleDescriptor(
    string Id,
    string Name,
    string TitleEn,
    string TitleTr,
    Severity DefaultSeverity,
    string DescriptionEn)
{
    public string HelpUri => $"https://github.com/Anilduz/kvkklint/blob/main/docs/rules/{Id}.md";
}

/// <summary>A finding before path and configured severity are attached.</summary>
public sealed record RuleHit(int Line, int Column, string MessageEn, string MessageTr);

public interface IRule
{
    RuleDescriptor Descriptor { get; }

    IEnumerable<RuleHit> Analyze(ParsedFile file);
}

internal static class Names
{
    public static string En(PersonalDataKind kind) => kind switch
    {
        PersonalDataKind.NationalId => "TC kimlik no",
        PersonalDataKind.Email => "e-mail",
        PersonalDataKind.Phone => "phone",
        PersonalDataKind.BirthDate => "birth date",
        PersonalDataKind.Iban => "IBAN",
        PersonalDataKind.LicensePlate => "licence plate",
        PersonalDataKind.Name => "name",
        PersonalDataKind.Address => "address",
        _ => "personal data",
    };

    public static string Tr(PersonalDataKind kind) => kind switch
    {
        PersonalDataKind.NationalId => "TC kimlik no",
        PersonalDataKind.Email => "e-posta",
        PersonalDataKind.Phone => "telefon",
        PersonalDataKind.BirthDate => "doğum tarihi",
        PersonalDataKind.Iban => "IBAN",
        PersonalDataKind.LicensePlate => "plaka",
        PersonalDataKind.Name => "ad soyad",
        PersonalDataKind.Address => "adres",
        _ => "kişisel veri",
    };

    public static string En(SpecialCategory c) => c switch
    {
        SpecialCategory.Health => "health",
        SpecialCategory.Religion => "religion/belief",
        SpecialCategory.Biometric => "biometric",
        SpecialCategory.Genetic => "genetic",
        SpecialCategory.Political => "political opinion",
        SpecialCategory.TradeUnion => "trade union membership",
        SpecialCategory.Criminal => "criminal conviction",
        SpecialCategory.Ethnicity => "race/ethnic origin",
        SpecialCategory.SexualLife => "sexual life",
        SpecialCategory.Dress => "dress/attire",
        SpecialCategory.Association => "association/foundation membership",
        _ => "special category",
    };

    public static string Tr(SpecialCategory c) => c switch
    {
        SpecialCategory.Health => "sağlık",
        SpecialCategory.Religion => "din/inanç",
        SpecialCategory.Biometric => "biyometrik",
        SpecialCategory.Genetic => "genetik",
        SpecialCategory.Political => "siyasi düşünce",
        SpecialCategory.TradeUnion => "sendika üyeliği",
        SpecialCategory.Criminal => "ceza mahkûmiyeti",
        SpecialCategory.Ethnicity => "ırk/etnik köken",
        SpecialCategory.SexualLife => "cinsel hayat",
        SpecialCategory.Dress => "kılık kıyafet",
        SpecialCategory.Association => "dernek/vakıf üyeliği",
        _ => "özel nitelikli",
    };
}
