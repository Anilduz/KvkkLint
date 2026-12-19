using KvkkLint.Core;

namespace KvkkLint.Tests;

public class Kvkk001MissingNoticeTests
{
    [Fact]
    public void Form_with_email_and_no_notice_link_is_reported()
    {
        var findings = Lint.Html("""<form><input type="email" name="email"></form>""");
        Assert.Equal(["KVKK001"], findings.Ids());
        Assert.Equal(Severity.Error, findings[0].Severity);
        Assert.Contains("e-mail", findings[0].MessageEn);
        Assert.Contains("e-posta", findings[0].MessageTr);
    }

    [Theory]
    [InlineData("""<a href="/aydinlatma-metni">Bilgi</a>""")]
    [InlineData("""<a href="/legal">KVKK Aydınlatma Metni</a>""")]
    [InlineData("""<a href="/privacy-policy">Read more</a>""")]
    [InlineData("""<a href="/gizlilik">Gizlilik</a>""")]
    public void Notice_link_inside_form_passes(string link)
    {
        Assert.Empty(Lint.Html($"""<form><input name="telefon">{link}</form>"""));
    }

    [Fact]
    public void Notice_link_right_next_to_the_form_passes()
    {
        Assert.Empty(Lint.Html("""<div><form><input name="adSoyad"></form><small><a href="/kvkk">KVKK</a></small></div>"""));
    }

    [Fact]
    public void Form_without_personal_data_is_ignored()
    {
        Assert.Empty(Lint.Html("""<form><input type="search" name="q" placeholder="Ürün ara"><input name="company_name"></form>"""));
    }

    [Fact]
    public void Login_form_is_not_reported_but_signup_with_password_is()
    {
        Assert.Empty(Lint.Html("""<form><input type="email" name="email"><input type="password" name="password"></form>"""));
        Assert.Equal(["KVKK001"], Lint.Html("""<form><input name="adSoyad"><input type="email"><input type="password"></form>""").Ids());
    }

    [Fact]
    public void Link_with_unrelated_text_does_not_count()
    {
        Assert.Equal(["KVKK001"], Lint.Html("""<form><input name="phone"><a href="/about">About us</a></form>""").Ids());
    }
}

public class Kvkk002PreCheckedTests
{
    [Fact]
    public void Prechecked_consent_box_is_reported()
    {
        var f = Lint.Html($"""<form>{Lint.Notice}<label><input type="checkbox" checked> Kabul ediyorum</label></form>""");
        Assert.Equal(["KVKK002"], f.Ids());
    }

    [Fact]
    public void Unchecked_consent_box_passes()
    {
        Assert.Empty(Lint.Html("""<form><label><input type="checkbox"> Kabul ediyorum</label></form>"""));
    }

    [Fact]
    public void Prechecked_box_that_is_not_a_consent_is_ignored()
    {
        Assert.Empty(Lint.Html("""<form><label><input type="checkbox" checked> Beni hatırla</label></form>"""));
    }

    [Fact]
    public void Jsx_checked_true_and_defaultChecked_are_detected()
    {
        var tsx = """
            export const F = () => (
              <form>
                <label><input type="checkbox" checked={true} /> I agree</label>
                <label><input type="checkbox" defaultChecked /> I accept</label>
                <label><input type="checkbox" checked={false} /> I consent</label>
              </form>
            );
            """;
        var f = Lint.File(tsx, "F.tsx");
        Assert.Equal(["KVKK002", "KVKK002"], f.Ids());
        Assert.Equal([3, 4], f.Select(x => x.Line));
    }
}

public class Kvkk003BundledConsentTests
{
    [Fact]
    public void Notice_and_explicit_consent_in_one_box_is_reported()
    {
        var f = Lint.Html("""<form><label><input type="checkbox"> Aydınlatma metnini okudum ve açık rıza veriyorum</label></form>""");
        Assert.Equal(["KVKK003"], f.Ids());
        Assert.Contains("separate", f[0].MessageEn);
    }

    [Fact]
    public void Required_explicit_consent_is_reported()
    {
        var f = Lint.Html("""<form><label><input type="checkbox" required> Verilerimin yurt dışına aktarılmasına açık rıza veriyorum</label></form>""");
        Assert.Equal(["KVKK003"], f.Ids());
        Assert.Contains("zorunlu", f[0].MessageTr);
    }

    [Fact]
    public void Explicit_consent_bundled_with_terms_is_reported()
    {
        Assert.Equal(["KVKK003"], Lint.Html("""<form><label><input type="checkbox"> I accept the terms and give explicit consent to processing</label></form>""").Ids());
    }

    [Fact]
    public void Separate_optional_explicit_consent_passes()
    {
        Assert.Empty(Lint.Html("""
            <form>
              <label><input type="checkbox" required> Aydınlatma metnini okudum.</label>
              <label><input type="checkbox"> Pazarlama analizi için açık rıza veriyorum.</label>
            </form>
            """));
    }
}

public class Kvkk004CommercialConsentTests
{
    [Fact]
    public void Commercial_consent_combined_with_terms_is_reported()
    {
        var f = Lint.Html("""<form><label><input type="checkbox"> Kullanım koşullarını ve kampanya e-postalarını kabul ediyorum</label></form>""");
        Assert.Equal(["KVKK004"], f.Ids());
    }

    [Fact]
    public void Prechecked_newsletter_is_reported_once_as_KVKK004()
    {
        var f = Lint.Html("""<form><label><input type="checkbox" checked> Bültene abone olmak istiyorum</label></form>""");
        Assert.Equal(["KVKK004"], f.Ids());
    }

    [Fact]
    public void Required_commercial_consent_is_reported()
    {
        Assert.Equal(["KVKK004"], Lint.Html("""<form><label><input type="checkbox" required> Ticari elektronik ileti almak istiyorum</label></form>""").Ids());
    }

    [Fact]
    public void Separate_optional_commercial_consent_passes()
    {
        Assert.Empty(Lint.Html("""<form><label><input type="checkbox" name="iys"> İYS kapsamında SMS ile kampanya bilgisi almak istiyorum</label></form>"""));
    }

    [Fact]
    public void Vue_bound_checked_true_is_detected()
    {
        var vue = """
            <template>
              <form>
                <label><input type="checkbox" :checked="true" /> Newsletter</label>
              </form>
            </template>
            """;
        Assert.Equal(["KVKK004"], Lint.File(vue, "N.vue").Ids());
    }
}

public class Kvkk005SpecialCategoryTests
{
    [Theory]
    [InlineData("""<textarea name="saglik_durumu"></textarea>""", "health")]
    [InlineData("""<input name="kanGrubu" placeholder="Kan grubu">""", "health")]
    [InlineData("""<select name="din"><option>-</option></select>""", "religion")]
    [InlineData("""<input type="file" name="fingerprint">""", "biometric")]
    [InlineData("""<label>Sendika üyeliği <input name="x1"></label>""", "trade union")]
    [InlineData("""<label>Adli sicil kaydı <input type="file" name="x2"></label>""", "criminal")]
    public void Special_category_without_consent_is_reported(string field, string category)
    {
        var f = Lint.Html($"""<form>{Lint.Notice}{field}</form>""");
        Assert.Equal(["KVKK005"], f.Ids());
        Assert.Contains(category, f[0].MessageEn);
    }

    [Fact]
    public void Separate_explicit_consent_naming_the_data_passes()
    {
        Assert.Empty(Lint.Html($"""
            <form>{Lint.Notice}
              <textarea name="saglik_durumu"></textarea>
              <label><input type="checkbox"> Sağlık verilerimin işlenmesine açık rıza veriyorum</label>
            </form>
            """));
    }

    [Fact]
    public void Generic_consent_that_does_not_name_special_data_is_not_enough()
    {
        var f = Lint.Html($"""
            <form>{Lint.Notice}
              <textarea name="hastalik"></textarea>
              <label><input type="checkbox"> Pazarlama için açık rıza veriyorum</label>
            </form>
            """);
        Assert.Equal(["KVKK005"], f.Ids());
    }

    [Fact]
    public void Consent_text_mentioning_special_data_category_phrase_passes()
    {
        Assert.Empty(Lint.Html($"""
            <form>{Lint.Notice}
              <input name="religion">
              <label><input type="checkbox"> I give explicit consent to processing of my special category data</label>
            </form>
            """));
    }
}

public class Kvkk006NationalIdTests
{
    [Fact]
    public void National_id_without_purpose_is_a_warning()
    {
        var f = Lint.Html($"""<form>{Lint.Notice}<label for="t">TC Kimlik No</label><input id="t" name="tckn"></form>""");
        Assert.Equal(["KVKK006"], f.Ids());
        Assert.Equal(Severity.Warning, f[0].Severity);
    }

    [Theory]
    [InlineData("""<div><label for="t">TC Kimlik No</label><input id="t" name="tckn"><small>e-Arşiv fatura için gereklidir.</small></div>""")]
    [InlineData("""<input name="tcKimlikNo" placeholder="TC kimlik no (fatura amacıyla)">""")]
    [InlineData("""<input name="national_id" aria-describedby="h"><p id="h">Required by law for invoicing.</p>""")]
    public void National_id_with_purpose_passes(string markup)
    {
        Assert.Empty(Lint.Html($"""<form>{Lint.Notice}{markup}</form>"""));
    }
}

public class Kvkk007TrackingTests
{
    [Theory]
    [InlineData("""<script async src="https://www.googletagmanager.com/gtag/js?id=G-1"></script>""", "Google Analytics")]
    [InlineData("""<script>(function(w,d,s,l,i){})(window,document,'script','dataLayer','GTM-ABCD12');</script>""", "Google Tag Manager")]
    [InlineData("""<script>fbq('init', '123');</script>""", "Meta Pixel")]
    [InlineData("""<script>(function(h,o,t,j,a,r){h._hjSettings={hjid:1};})(window,document,'https://static.hotjar.com/c/hotjar-','.js?sv=');</script>""", "Hotjar")]
    [InlineData("""<script src="https://mc.yandex.ru/metrika/tag.js"></script>""", "Yandex")]
    public void Ungated_tracker_is_reported(string script, string name)
    {
        var f = Lint.Html($"<html><head>{script}</head><body></body></html>");
        Assert.Equal(["KVKK007"], f.Ids());
        Assert.Contains(name, f[0].MessageEn);
    }

    [Theory]
    [InlineData("""<script type="text/plain" data-category="analytics" src="https://www.googletagmanager.com/gtag/js?id=G-1"></script>""")]
    [InlineData("""<script data-cookieconsent="statistics" src="https://static.hotjar.com/c/hotjar-1.js"></script>""")]
    [InlineData("""<script>if (window.cookieConsent?.analytics) { fbq('init', '1'); }</script>""")]
    [InlineData("""<script>gtag('consent', 'default', { analytics_storage: 'denied' });</script><script async src="https://www.googletagmanager.com/gtag/js?id=G-1"></script>""")]
    public void Consent_gated_tracker_passes(string script)
    {
        Assert.Empty(Lint.Html($"<html><head>{script}</head><body></body></html>"));
    }

    [Fact]
    public void Next_js_Script_component_is_detected()
    {
        var tsx = """
            import Script from "next/script";
            export default function Layout({ children }) {
              return (
                <html>
                  <body>
                    {children}
                    <Script src="https://www.googletagmanager.com/gtag/js?id=G-1" strategy="afterInteractive" />
                  </body>
                </html>
              );
            }
            """;
        var f = Lint.File(tsx, "layout.tsx");
        Assert.Equal(["KVKK007"], f.Ids());
        Assert.Equal(7, f[0].Line);
    }

    [Fact]
    public void Vue_component_script_block_is_not_treated_as_a_page_script()
    {
        var vue = """
            <template><div>hi</div></template>
            <script setup>
            // gtag('config', 'G-1') is called from a consent-aware composable
            </script>
            """;
        Assert.Empty(Lint.File(vue, "A.vue"));
    }
}

public class Kvkk008InsecureActionTests
{
    [Fact]
    public void Http_action_with_personal_data_is_reported()
    {
        var f = Lint.Html($"""<form action="http://example.com/send">{Lint.Notice}<input type="email"></form>""");
        Assert.Equal(["KVKK008"], f.Ids());
    }

    [Theory]
    [InlineData("https://example.com/send")]
    [InlineData("http://localhost:5000/send")]
    [InlineData("/send")]
    public void Https_relative_or_localhost_action_passes(string action)
    {
        Assert.Empty(Lint.Html($"""<form action="{action}">{Lint.Notice}<input type="email"></form>"""));
    }

    [Fact]
    public void Http_action_without_personal_data_is_ignored()
    {
        Assert.Empty(Lint.Html("""<form action="http://example.com/search"><input name="q"></form>"""));
    }
}
