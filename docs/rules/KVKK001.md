# KVKK001 — Form collecting personal data has no privacy notice link

| | |
|---|---|
| Default severity | error |
| Applies to | `<form>` elements with at least one personal-data field |

## What it checks

A form that asks for a name, e-mail, phone, address, TC kimlik no, birth date, IBAN, licence plate or special-category data must contain (or sit right next to) a link whose `href` or text looks like an aydınlatma metni / privacy notice: `aydinlatma`, `kvkk`, `gizlilik`, `privacy`, `kişisel veri`, `data protection`.

Links are looked for inside the form and inside the form's parent element, so small print directly under the form also counts.

Sign-in forms (a password field plus at most one identifier such as e-mail) are skipped; the notice belongs on the sign-up form.

## Neden önemli? (TR)

KVKK m. 10 uyarınca veri sorumlusu, kişisel veriyi elde ederken ilgili kişiyi aydınlatmakla yükümlüdür. Formun bulunduğu yerde aydınlatma metnine ulaşılamıyorsa bu yükümlülüğün yerine getirildiğini göstermek zorlaşır.

## Why it matters (EN)

Under article 10 of Law No. 6698 the controller has to inform people at the time their data is collected. The form is that moment.

## Bad

```html
<form action="/iletisim" method="post">
  <input name="adSoyad" placeholder="Ad Soyad">
  <input type="email" name="email">
  <button>Gönder</button>
</form>
```

## Good

```html
<form action="/iletisim" method="post">
  <input name="adSoyad" placeholder="Ad Soyad">
  <input type="email" name="email">
  <p>Verileriniz <a href="/aydinlatma-metni">Aydınlatma Metni</a> kapsamında işlenir.</p>
  <button>Gönder</button>
</form>
```

## Suppressing

If the notice is shown some other way (a modal, a previous step), suppress it on the `<form>` line:

```html
<!-- kvkklint-disable-next-line KVKK001 -->
<form>...</form>
```
