# KVKK008 — Form posts personal data over plain http://

| | |
|---|---|
| Default severity | error |
| Applies to | `<form action="http://...">` with personal-data fields |

## What it checks

The form's `action` starts with `http://`. `localhost`, `127.0.0.1` and `*.localhost` are allowed.

## Neden önemli? (TR)

KVKK m. 12 veri sorumlusuna, kişisel verilerin hukuka aykırı erişilmesini önlemek için uygun güvenlik düzeyini sağlama yükümlülüğü getirir. Kişisel verinin şifrelenmemiş bağlantı üzerinden gönderilmesi bu yükümlülükle bağdaşmaz.

## Why it matters (EN)

Article 12 requires appropriate technical measures. Sending names, phone numbers or health data in clear text over the network is not one.

## Bad

```html
<form action="http://forms.example.com/contact" method="post">
```

## Good

```html
<form action="https://forms.example.com/contact" method="post">
```
