# KVKK003 — Explicit consent bundled with the notice or made mandatory

| | |
|---|---|
| Default severity | error |
| Applies to | checkboxes whose label mentions açık rıza / explicit consent |

## What it checks

1. **Bundling.** One checkbox both acknowledges the aydınlatma metni (or accepts terms / a membership agreement) and gives açık rıza, e.g. *"Aydınlatma metnini okudum, kişisel verilerimin işlenmesine açık rıza veriyorum."*
2. **Conditioning.** A checkbox that gives açık rıza is `required` (or `required: true` in react-hook-form, `aria-required="true"`), so the form cannot be sent without consenting.

## Neden önemli? (TR)

Aydınlatma bir bilgilendirme yükümlülüğüdür ve onay gerektirmez; açık rıza ise ayrı ve özgür bir irade beyanıdır. İkisini tek kutuda birleştirmek ya da açık rızayı hizmetin ön koşulu yapmak rızanın özgürlüğünü tartışmalı hâle getirir.

Mart 2026'da basına yansıyan haberlere göre Kişisel Verileri Koruma Kurulu, açık rıza metni ile aydınlatma metninin ayrı düzenlenmesi gerektiğine ilişkin bir ilke kararı almıştır. Haber kaynağı (hukuki görüş değildir): <https://www.alomaliye.com/2026/03/24/kvkkdan-yeni-ilke-karari-acik-riza-metni-ile-aydinlatma-metni-artik-ayri-duzenlenmeli/>. Kararın resmî metnini ve güncel durumunu KVKK'nın kendi yayınlarından doğrulayın.

## Why it matters (EN)

The privacy notice is information; it is not something the person consents to. Explicit consent is a separate, freely given choice and cannot be a condition for using a service when the processing is not necessary for it. A 2026 principle decision of the Turkish Data Protection Board, as reported in the press (link above), says the two texts must be kept separate.

## Bad

```html
<label>
  <input type="checkbox" required>
  <a href="/aydinlatma">Aydınlatma Metni</a>'ni okudum ve açık rıza veriyorum.
</label>
```

## Good

```html
<p>Verileriniz <a href="/aydinlatma">Aydınlatma Metni</a> kapsamında işlenir.</p>
<label>
  <input type="checkbox" name="acikRiza">
  <a href="/acik-riza">Açık Rıza Metni</a> kapsamında verilerimin yurt dışına aktarılmasına açık rıza veriyorum. (İsteğe bağlı)
</label>
```
