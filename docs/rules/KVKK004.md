# KVKK004 — Commercial message consent is bundled, pre-checked or required

| | |
|---|---|
| Default severity | error |
| Applies to | checkboxes about campaigns, newsletters, İYS, ticari elektronik ileti, marketing |

## What it checks

A checkbox whose label mentions commercial electronic messages (`ticari elektronik ileti`, `İYS`, `kampanya`, `bülten`, `newsletter`, `pazarlama`, `marketing`, `special offers`...) and that:

- is combined with the privacy notice, terms/membership agreement or special-category consent in the same box, or
- is ticked by default, or
- is required.

## Neden önemli? (TR)

Ticari elektronik ileti onayı 6563 sayılı Kanun ve İleti Yönetim Sistemi (İYS) kurallarına tabidir ve KVKK kapsamındaki aydınlatma/açık rıza süreçlerinden ayrı tutulmalıdır. Onay isteğe bağlı olmalı, varsayılan olarak işaretli olmamalı ve üyelik sözleşmesine "gömülmemelidir".

## Why it matters (EN)

Marketing opt-ins are governed by the e-commerce law and İYS in addition to KVKK. They should be their own optional, unticked checkbox.

## Bad

```tsx
<label>
  <input type="checkbox" {...register("newsletter")} defaultChecked />
  Send me the newsletter and special offers
</label>
```

```html
<label><input type="checkbox" required> Üyelik sözleşmesini ve kampanya iletilerini kabul ediyorum.</label>
```

## Good

```html
<label><input type="checkbox" name="iys"> Kampanyalardan haberdar olmak için ticari elektronik ileti almak istiyorum. (İsteğe bağlı)</label>
```
