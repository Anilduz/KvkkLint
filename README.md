# kvkklint

A linter that reads your web forms and tells you where they are likely to break Turkey's personal data law (KVKK, Law No. 6698): no link to the privacy notice, consent boxes ticked in advance, explicit consent glued to the notice, newsletter opt-ins hidden inside the membership agreement, health questions without consent, Google Analytics firing before the cookie banner, forms posting over `http://`.

It works on HTML, Razor (`.cshtml`, `.razor`), React (`.jsx`, `.tsx`) and Vue (`.vue`) files. It runs as a CLI, in GitHub Actions with SARIF code-scanning annotations, and as an MCP server so coding agents can check the forms they write before you ever see them.

> **Not legal advice.** kvkklint is a heuristic static checker. A clean run does not mean a site is compliant, and a finding is not a legal conclusion. Have your notices and consent texts reviewed by a lawyer.

## Why

Landing pages, sign-up forms and booking pages are now often written by an AI assistant in one go. They look finished, but the generated form usually has no aydınlatma metni link, a single "I accept everything" checkbox and the analytics snippet pasted straight into `<head>`. These are mechanical mistakes, and a linter can catch them in review the way ESLint catches unused variables.

## Quick start

Requires the .NET 10 SDK.

```bash
git clone https://github.com/Anilduz/kvkklint
cd kvkklint
dotnet run --project src/KvkkLint.Cli -- scan samples/bad-site
```

Or install it as a global tool from a local build:

```bash
dotnet pack -c Release -o artifacts
dotnet tool install --global KvkkLint --add-source ./artifacts
kvkklint scan ./my-site
```

Sample output:

```
register.html
  register.html:15:5  warning  KVKK006  TC kimlik no is requested without saying why. ...
  register.html:19:7  error    KVKK003  One checkbox both acknowledges the privacy notice/terms and gives açık rıza. ...
  register.html:31:7  error    KVKK002  Consent checkbox is pre-checked. ...

✖ 13 problem(s) in 5 file(s) (12 error(s), 1 warning(s), 0 info)
```

### Options

```
kvkklint scan <path> [options]
  -f, --format <text|json|sarif>   Output format (default: text)
  -o, --output <file>              Write the report to a file
      --fail-on <error|warning|info|none>
                                   Exit 1 when a finding at or above this level exists (default: error)
  -c, --config <file>              Use this config instead of discovering .kvkklint.json
      --lang <en|tr>               Message language (default: en)
      --no-color                   Plain output (NO_COLOR is honoured too)
kvkklint rules                     List the rules
```

Exit codes: `0` clean, `1` findings at or above `--fail-on`, `2` bad arguments or unreadable path.

## Rules

| Id | Default | What it flags |
|---|---|---|
| [KVKK001](docs/rules/KVKK001.md) | error | A form collecting personal data has no link to an aydınlatma metni / privacy notice |
| [KVKK002](docs/rules/KVKK002.md) | error | A consent checkbox is pre-checked (`checked`, `defaultChecked`, `checked={true}`, `:checked="true"`) |
| [KVKK003](docs/rules/KVKK003.md) | error | Açık rıza is bundled with the notice acknowledgement or terms in one checkbox, or is `required` |
| [KVKK004](docs/rules/KVKK004.md) | error | Commercial message (İYS, campaign, newsletter) consent is bundled with another approval, pre-checked or required |
| [KVKK005](docs/rules/KVKK005.md) | error | Special-category data (health, religion, biometrics, union, criminal record...) without a separate açık rıza that names it |
| [KVKK006](docs/rules/KVKK006.md) | warning | TC kimlik no is requested with no purpose stated nearby |
| [KVKK007](docs/rules/KVKK007.md) | error | Google Analytics, GTM, Meta Pixel, Hotjar, Yandex Metrica (and a few more) load without a consent gate |
| [KVKK008](docs/rules/KVKK008.md) | error | A form posts personal data to a plain `http://` action |

Personal-data fields are recognised from `type`, `name`, `id`, `autocomplete`, `placeholder`, `aria-label`, labels and binding attributes (`asp-for`, `v-model`, `@bind-Value`, react-hook-form `register("...")`), in Turkish and English, with Turkish suffixes and dotted/dotless i handled (`E-posta adresiniz`, `TCKimlikNo`, `DİNİNİZ`).

KVKK003 follows the principle decision of the Personal Data Protection Board that the açık rıza text and the aydınlatma text must be prepared separately, [as reported in March 2026](https://www.alomaliye.com/2026/03/24/kvkkdan-yeni-ilke-karari-acik-riza-metni-ile-aydinlatma-metni-artik-ayri-duzenlenmeli/) (news source, check the official text). KVKK007 follows the KVKK [Çerez Uygulamaları Hakkında Rehber](https://kvkk.gov.tr/Icerik/7353/Cerez-Uygulamalari-Hakkinda-Rehber).

Try it on the samples: [`samples/bad-site`](samples/bad-site) triggers every rule and [`samples/good-site`](samples/good-site) passes. Both use made-up businesses and `example.com` addresses only.

## Configuration

Put a `.kvkklint.json` in the scanned folder or any parent up to the repository root:

```jsonc
{
  // globs relative to the scan root, added to the built-in ignores
  // (node_modules, bin, obj, dist, build, .next, .nuxt, vendor, wwwroot/lib...)
  "ignore": ["legacy/**", "**/*.stories.tsx"],

  // off | info | warning | error
  "rules": {
    "KVKK006": "error",
    "KVKK007": "warning"
  }
}
```

Suppress a single finding with a comment on the line above, in whatever comment syntax the file uses:

```html
<!-- kvkklint-disable-next-line KVKK001 -->
<form>...</form>
```

```tsx
{/* kvkklint-disable-next-line KVKK001 -- the notice is shown in the modal */}
<form onSubmit={...}>
```

```cshtml
@* kvkklint-disable-next-line KVKK007 *@
```

`kvkklint-disable-line` works on the same line and `kvkklint-disable-file KVKK007` for the whole file. Leaving out the rule ids suppresses all rules.

## GitHub Actions

The repository is itself a composite action. It builds kvkklint from source, uploads SARIF so findings appear as code-scanning alerts on the pull request, and then fails the job if needed:

```yaml
name: kvkklint
on: [push, pull_request]

permissions:
  contents: read
  security-events: write

jobs:
  kvkk:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: Anilduz/kvkklint@main
        with:
          path: src/web
          fail-on: error        # error | warning | info | none
```

Inputs: `path` (default `.`), `fail-on` (default `error`), `upload-sarif` (default `true`), `sarif-file` (default `kvkklint.sarif`), `lang` (`en`/`tr`). Output: `exit-code`.

Without the action:

```yaml
- uses: actions/setup-dotnet@v4
  with: { dotnet-version: 10.0.x }
- run: dotnet tool install --global KvkkLint --add-source ./artifacts   # or from NuGet once published
- run: kvkklint scan . --format sarif --output kvkklint.sarif --fail-on none
- uses: github/codeql-action/upload-sarif@v4
  with: { sarif_file: kvkklint.sarif }
```

## MCP server for coding agents

`kvkklint-mcp` is a stdio [Model Context Protocol](https://modelcontextprotocol.io) server. It exposes three tools:

| Tool | Arguments | Returns |
|---|---|---|
| `check_snippet` | `content`, `fileType` (`html`, `cshtml`, `razor`, `tsx`, `jsx`, `vue`), `lang` (`en`/`tr`) | Findings with line numbers and doc links, as text |
| `scan_path` | `path` | JSON report for a file or folder |
| `list_rules` | – | The rule list |

Build it once:

```bash
dotnet build src/KvkkLint.Mcp -c Release
# server binary: src/KvkkLint.Mcp/bin/Release/net10.0/kvkklint-mcp.dll
```

or install it as a tool (`dotnet pack -c Release -o artifacts && dotnet tool install --global KvkkLint.Mcp --add-source ./artifacts`), which puts `kvkklint-mcp` on your PATH.

**Claude Code**

```bash
claude mcp add kvkklint -- kvkklint-mcp
# or, from a clone without installing:
claude mcp add kvkklint -- dotnet run --project /path/to/kvkklint/src/KvkkLint.Mcp
```

**Cursor** (`.cursor/mcp.json`)

```json
{
  "mcpServers": {
    "kvkklint": { "command": "kvkklint-mcp" }
  }
}
```

**VS Code** (`.vscode/mcp.json`)

```json
{
  "servers": {
    "kvkklint": { "type": "stdio", "command": "kvkklint-mcp" }
  }
}
```

Then add a line to your agent instructions (CLAUDE.md, `.cursor/rules`, `copilot-instructions.md`):

> After writing or changing any form, page layout or analytics snippet, call the kvkklint `check_snippet` tool on it and fix what it reports.

## Limitations

- Templates are not compiled. HTML goes through [AngleSharp](https://anglesharp.github.io); Razor, JSX and Vue are rewritten into HTML by a tolerant tokenizer first (JSX `{...}` attributes become strings, self-closing components are expanded, common form components are mapped). Unusual syntax may be misread.
- Only what is written in the markup is seen. Values computed in code (`v-model="accepted"` starting as `true`, `checked={state.ok}`, labels from i18n keys like `t('form.email')`) are invisible, and so are fields rendered by a component defined in another file, and scripts added from JavaScript.
- A form is a `<form>` element (or `EditForm`, `v-form`, `el-form`...). Inputs without a form around them are not checked.
- Classification is keyword-based. Expect some false positives and negatives; suppress them with comments or the config.
- The rules cover the form-level items that can be checked mechanically. They say nothing about whether your aydınlatma metni is correct, about VERBİS, retention periods, data transfers or anything else.

## Türkçe özet

**kvkklint**, web sitelerindeki formları tarayıp KVKK (6698 sayılı Kanun) açısından sık yapılan hataları bulan bir statik analiz aracıdır. Özellikle yapay zekâ ile hızlıca üretilen sitelerde görülen şu sorunları yakalar:

- kişisel veri toplayan formda aydınlatma metni bağlantısı olmaması (KVKK001),
- önceden işaretli onay kutuları (KVKK002),
- açık rızanın aydınlatma metniyle aynı kutuda alınması veya zorunlu tutulması (KVKK003),
- ticari elektronik ileti / İYS onayının başka onaylarla birleştirilmesi, önceden işaretli veya zorunlu olması (KVKK004),
- sağlık, din, biyometrik gibi özel nitelikli verilerin ayrı açık rıza olmadan toplanması (KVKK005),
- TC kimlik numarasının amacı belirtilmeden istenmesi (KVKK006),
- Google Analytics, Meta Pixel, Hotjar, Yandex Metrica gibi betiklerin çerez onayı alınmadan yüklenmesi (KVKK007),
- kişisel verinin `http://` üzerinden gönderilmesi (KVKK008).

HTML, Razor, React (JSX/TSX) ve Vue dosyalarını okur; komut satırından, GitHub Actions'ta (SARIF ile kod tarama uyarıları) ve MCP sunucusu olarak yapay zekâ kod asistanlarının içinden çalıştırılabilir. Mesajlar `--lang tr` ile Türkçe alınabilir.

**Bu araç hukuki görüş değildir.** Temiz bir tarama sitenin KVKK'ya uygun olduğu anlamına gelmez. Aydınlatma ve açık rıza metinlerinizi mutlaka bir avukata kontrol ettirin.

## Development

```bash
dotnet build
dotnet test
dotnet pack -c Release -o artifacts
```

Project layout:

```
src/KvkkLint.Core   parsing, classification, rules, reporters
src/KvkkLint.Cli    `kvkklint` dotnet tool
src/KvkkLint.Mcp    `kvkklint-mcp` MCP server
tests/              xUnit tests
samples/            bad-site and good-site
docs/rules/         one page per rule
action.yml          composite GitHub Action
```

## License

[MIT](LICENSE) © 2026 Anıl Düz
