# KVKK006 — TC kimlik no field without a stated purpose

| | |
|---|---|
| Default severity | warning |
| Applies to | fields named or labelled `tc`, `tckn`, `tcKimlikNo`, `kimlik no`, `national id`... |

## What it checks

The field's label, placeholder, `aria-describedby` text, surrounding container or the next two sibling elements should say why the number is needed: `amacıyla`, `fatura`, `e-Arşiv`, `yasal zorunluluk`, `mevzuat`, `required by law`, `verification`...

## Neden önemli? (TR)

KVKK m. 4 veri minimizasyonu (amaçla bağlantılı, sınırlı ve ölçülü olma) ilkesini öngörür. TC kimlik numarası çoğu iletişim/üyelik formunda gerekli değildir; gerçekten gerekiyorsa nedenini alanın yanında belirtmek kullanıcıya şeffaflık sağlar.

## Why it matters (EN)

Data minimisation. National ID numbers are rarely needed; when they are (invoicing, legal obligations), say so where the user types it.

## Bad

```html
<label for="tckn">TC Kimlik No</label>
<input id="tckn" name="tckn">
```

## Good

```html
<label for="tckn">TC Kimlik No</label>
<input id="tckn" name="tckn" aria-describedby="tckn-help">
<small id="tckn-help">Yalnızca e-Arşiv fatura düzenlemek amacıyla istenir.</small>
```
