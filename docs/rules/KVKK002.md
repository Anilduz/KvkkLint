# KVKK002 — Consent checkbox is pre-checked

| | |
|---|---|
| Default severity | error |
| Applies to | checkboxes whose label reads like a consent or approval |

## What it checks

A checkbox whose label mentions consent, approval or acknowledgement (`onay`, `kabul`, `rıza`, `izin`, `agree`, `accept`, `consent`...) and which is ticked by default:

- HTML: `checked`
- React: `checked={true}`, `defaultChecked`, `defaultChecked={true}`
- Vue: `:checked="true"`
- Angular: `[checked]="true"`

Pre-checked commercial-message boxes are reported by [KVKK004](KVKK004.md) instead, so the same box is not reported twice.

## Neden önemli? (TR)

Açık rıza "belirli bir konuya ilişkin, bilgilendirilmeye dayanan ve özgür iradeyle açıklanan" bir irade beyanıdır. Önceden işaretlenmiş bir kutu kişinin kendi beyanını göstermez.

## Why it matters (EN)

Consent has to be an affirmative act by the person. A box that is already ticked records the site's choice, not theirs.

## Bad

```html
<label><input type="checkbox" name="profil" checked> Kişiselleştirilmiş öneriler için verilerimin işlenmesini kabul ediyorum.</label>
```

## Good

```html
<label><input type="checkbox" name="profil"> Kişiselleştirilmiş öneriler için verilerimin işlenmesine açık rıza veriyorum. (İsteğe bağlı)</label>
```

## Limits

Only static values are visible. A box bound with `v-model="accepted"` where `accepted` starts as `true` in script code is not detected.
