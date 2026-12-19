namespace KvkkLint.Core.Rules;

/// <summary>The built-in rules, in id order.</summary>
public static class RuleSet
{
    public static IReadOnlyList<IRule> All { get; } =
    [
        new MissingPrivacyNoticeRule(),
        new PreCheckedConsentRule(),
        new BundledExplicitConsentRule(),
        new CommercialMessageConsentRule(),
        new SpecialCategoryWithoutConsentRule(),
        new NationalIdWithoutPurposeRule(),
        new UngatedTrackingScriptRule(),
        new InsecureFormActionRule(),
    ];

    public static RuleDescriptor? Find(string id) =>
        All.Select(r => r.Descriptor).FirstOrDefault(d => d.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
}
