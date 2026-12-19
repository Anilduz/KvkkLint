using System.Text.RegularExpressions;
using KvkkLint.Core.Parsing;

namespace KvkkLint.Core.Rules;

/// <summary>KVKK007: analytics/advertising scripts loaded before any consent decision.</summary>
public sealed partial class UngatedTrackingScriptRule : IRule
{
    private static readonly (string Name, Regex Pattern)[] Trackers =
    [
        ("Google Analytics (gtag.js)", new(@"googletagmanager\.com/gtag/js|gtag\s*\(\s*['""]config['""]", RegexOptions.IgnoreCase)),
        ("Google Analytics (analytics.js)", new(@"google-analytics\.com/(analytics|ga)\.js", RegexOptions.IgnoreCase)),
        ("Google Tag Manager", new(@"googletagmanager\.com/gtm\.js|GTM-[A-Z0-9]{4,}", RegexOptions.IgnoreCase)),
        ("Meta Pixel", new(@"connect\.facebook\.net/[^'""\s]*/fbevents\.js|fbq\s*\(\s*['""]init['""]", RegexOptions.IgnoreCase)),
        ("Hotjar", new(@"static\.hotjar\.com|hotjar\.com/c/hotjar|_hjSettings", RegexOptions.IgnoreCase)),
        ("Yandex Metrica", new(@"mc\.yandex\.(ru|com)/metrika|\bym\s*\(\s*\d+\s*,\s*['""]init['""]", RegexOptions.IgnoreCase)),
        ("TikTok Pixel", new(@"analytics\.tiktok\.com", RegexOptions.IgnoreCase)),
        ("Microsoft Clarity", new(@"clarity\.ms/tag", RegexOptions.IgnoreCase)),
        ("LinkedIn Insight Tag", new(@"snap\.licdn\.com", RegexOptions.IgnoreCase)),
    ];

    [GeneratedRegex(@"consent|cookiebot|onetrust|klaro|iubenda|didomi|cookieyes|usercentrics|cookie_?yes|cookieconsent", RegexOptions.IgnoreCase)]
    private static partial Regex ConsentMarker();

    [GeneratedRegex(@"gtag\s*\(\s*['""]consent['""]\s*,\s*['""]default['""][^)]*denied", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex GoogleConsentModeDefaultDenied();

    public RuleDescriptor Descriptor { get; } = new(
        "KVKK007", "UngatedTrackingScript",
        "Analytics/advertising script loaded without a consent gate",
        "Analitik/reklam betiği çerez onayı alınmadan yükleniyor",
        Severity.Error,
        "Per the KVKK cookie guideline, analytics and marketing cookies need açık rıza before they are set; the script should wait for the consent banner.");

    public IEnumerable<RuleHit> Analyze(ParsedFile file)
    {
        var consentModeDenied = file.Scripts.Any(s => GoogleConsentModeDefaultDenied().IsMatch(s.Body));

        foreach (var script in file.Scripts.Where(s => !s.IsComponentCode))
        {
            var haystack = $"{script.Src} {script.Body}";
            var tracker = Trackers.FirstOrDefault(t => t.Pattern.IsMatch(haystack));
            if (tracker.Name is null || IsGated(script, haystack))
            {
                continue;
            }

            if (consentModeDenied && tracker.Name.StartsWith("Google", StringComparison.Ordinal))
            {
                continue;
            }

            yield return new RuleHit(script.Line, script.Column,
                $"{tracker.Name} is loaded unconditionally. Load it only after the visitor accepts analytics/marketing cookies.",
                $"{tracker.Name} koşulsuz yükleniyor. Ziyaretçi analitik/pazarlama çerezlerine onay verdikten sonra yükleyin.");
        }
    }

    private static bool IsGated(ScriptInfo script, string haystack)
    {
        var type = script.Type.ToLowerInvariant();
        if (type is "text/plain" || type.Contains("consent", StringComparison.Ordinal))
        {
            return true;
        }

        if (script.Element.Attributes.Any(a =>
                a.Name.Contains("consent", StringComparison.OrdinalIgnoreCase)
                || a.Name.Contains("cookie", StringComparison.OrdinalIgnoreCase)
                || a.Name.Equals("data-category", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return ConsentMarker().IsMatch(haystack);
    }
}
