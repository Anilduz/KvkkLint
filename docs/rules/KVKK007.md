# KVKK007 — Analytics/advertising script loaded without a consent gate

| | |
|---|---|
| Default severity | error |
| Applies to | `<script>` elements in HTML, layouts and pages (including Next.js `<Script>`) |

## What it checks

A script that loads or initialises one of these trackers:

- Google Analytics (`gtag/js`, `gtag('config', ...)`, `analytics.js`)
- Google Tag Manager (`gtm.js`, `GTM-XXXX`)
- Meta Pixel (`fbevents.js`, `fbq('init', ...)`)
- Hotjar, Yandex Metrica, TikTok Pixel, Microsoft Clarity, LinkedIn Insight Tag

and shows no sign of a consent gate. The script is treated as gated when:

- `type="text/plain"` (the pattern used by most consent managers) or a type containing `consent`,
- it has an attribute such as `data-cookieconsent`, `data-cookiecategory`, `data-category`,
- its code checks consent (`consent`, Cookiebot, OneTrust, Klaro, iubenda, Didomi, CookieYes, Usercentrics...),
- for Google tags only: the page sets Google Consent Mode defaults to `denied` (`gtag('consent', 'default', {... 'denied' ...})`).

Top-level `<script>` blocks of Vue single-file components are component code and are skipped.

## Neden önemli? (TR)

KVKK'nın [Çerez Uygulamaları Hakkında Rehberi](https://kvkk.gov.tr/Icerik/7353/Cerez-Uygulamalari-Hakkinda-Rehber), zorunlu olmayan analitik ve pazarlama/reklam çerezleri için ilgili kişinin açık rızasının çerez kullanılmadan önce alınması gerektiğini belirtir. Betik sayfa açılır açılmaz yükleniyorsa bu sıralama sağlanmamış olur.

## Why it matters (EN)

The KVKK cookie guideline says non-essential analytics and marketing cookies need explicit consent before they are set. A tag that runs on page load sets them first.

## Bad

```html
<script async src="https://www.googletagmanager.com/gtag/js?id=G-XXXX"></script>
```

## Good

```html
<script type="text/plain" data-category="analytics"
        data-src="https://www.googletagmanager.com/gtag/js?id=G-XXXX"></script>
```

## Limits

Scripts injected from JavaScript (`document.createElement('script')`, `@next/third-parties`, npm SDKs) are not seen. A consent check written in an unusual way may still be flagged; suppress with `kvkklint-disable-next-line KVKK007`.
