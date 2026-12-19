# KVKK005 — Special-category data collected without separate explicit consent

| | |
|---|---|
| Default severity | error |
| Applies to | forms with fields about health, religion, biometrics, genetics, political opinion, trade union, criminal record, ethnicity, sexual life, dress, association membership |

## What it checks

A form has a field whose name, label or placeholder matches a special category (KVKK m. 6), for example `saglik`, `kan grubu`, `kronik rahatsızlık`, `din`, `mezhep`, `parmak izi`, `sendika`, `adli sicil`, and there is no checkbox in the same form that

- gives açık rıza / explicit consent, **and**
- names the special data (e.g. *"Sağlık verilerimin işlenmesine açık rıza veriyorum"*, or *"özel nitelikli kişisel verilerimin"*).

## Neden önemli? (TR)

Özel nitelikli kişisel veriler ayrımcılığa yol açma riski nedeniyle daha sıkı korunur. Kamuya açık bir formda bu verileri toplarken genellikle veriyi açıkça adlandıran ayrı bir açık rıza alınması gerekir. Hangi hukuki sebebin uygulanacağı somut olaya bağlıdır; bir hukukçuya danışın.

## Why it matters (EN)

Article 6 data is more strictly protected. On a public form the usual basis is a separate explicit consent that names the data.

## Bad

```html
<form>
  <input name="adSoyad">
  <textarea name="saglikDurumu" placeholder="Kronik rahatsızlıklarınız"></textarea>
  <a href="/aydinlatma">Aydınlatma Metni</a>
</form>
```

## Good

```html
<form>
  <input name="adSoyad">
  <textarea name="saglikDurumu" placeholder="Kronik rahatsızlıklarınız (isteğe bağlı)"></textarea>
  <a href="/aydinlatma">Aydınlatma Metni</a>
  <label><input type="checkbox" name="saglikRiza"> Sağlık verilerimin randevu planlaması için işlenmesine açık rıza veriyorum.</label>
</form>
```

## Limits

Keyword matching can miss fields with unusual names and can flag harmless ones (a "health insurance company" dropdown). Suppress with `kvkklint-disable-next-line KVKK005` above the field.
