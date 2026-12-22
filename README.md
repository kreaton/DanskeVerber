# DanskeVerber

[![Live app](https://img.shields.io/badge/live%20app-open-2ea44f)](https://kreaton.github.io/DanskeVerber/)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
[![Data: CC BY-SA 4.0](https://img.shields.io/badge/data-CC%20BY--SA%204.0-lightgrey)](#license--authorship)
![Blazor WebAssembly](https://img.shields.io/badge/Blazor-WebAssembly-lightgrey)
![.NET 11](https://img.shields.io/badge/.NET-11-lightgrey)
![SQLite](https://img.shields.io/badge/SQLite-in%20the%20browser-lightgrey)
![Installable web app](https://img.shields.io/badge/PWA-installable-lightgrey)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/DanskeVerber?style=flat&logo=github&color=yellow)](https://github.com/kreaton/DanskeVerber/stargazers)

⭐ If DanskeVerber helps you with your Danish, [star it on GitHub](https://github.com/kreaton/DanskeVerber). It's free, it's made by one developer, and stars are how other people find it. I'd also be grateful if you [buy me a coffee ☕](https://www.buymeacoffee.com/phejndorf) to show your appreciation.

![DanskeVerber: every Danish verb, every tense, with the irregular forms in red](images/banner.png)

**Conjugation tables for 2,300 Danish verbs, with the irregular forms in red and every tense explained.**

**Open it: <https://kreaton.github.io/DanskeVerber/>**

DanskeVerber is the Danish sister of [Coniuga](https://github.com/kreaton/Coniuga) (Italian) and
[Konjugieren](https://github.com/kreaton/Konjugieren) (German), and is built the same way.

Type a verb and you get every tense, active and passive, with the right auxiliary, the infinitive and
participles, definitions and pronunciation. Every form that doesn't follow the regular pattern is shown
in red, so *drak, drukket* stand out from *drikker, drikkes*.

- **Search by infinitive or by any form.** Typing *gik*, *var* or *lagde* finds *gå*, *være* and
  *lægge*, and says which tense the form is.
- **Every tense.** Present and past, the perfect tenses with *have* or *være* (verbs that take both
  show both: *har/er glemt*), the future with *vil*, the conditional with *ville*.
- **Both passives.** The s-passive from Wiktionary (*spises, spistes*) and the *blive* passive
  (*bliver spist, er blevet spist*), which the app builds for transitive verbs.
- **One row per tense.** Danish verbs don't change for the person (*jeg/du/han/vi/I/de spiser*), so
  each tense is one line instead of a six-person table.
- **Irregular forms in red.** Each verb is compared with the regular pattern of its group (group 1:
  *-ede, -et*; group 2: *-te, -t*), so you see exactly what you have to learn by heart: the strong
  verbs (*gik, drak*), the irregular ones (*lagde, vidste*) and the modals (*kan, skal*).
- **The tenses explained.** The [tense guide](https://kreaton.github.io/DanskeVerber/guide) says in
  plain English what each tense is used for, how the regular forms are built, and gives example
  sentences. Every tense on a verb page links to its section.
- **Nothing to install.** It's a static web app: the whole database is downloaded once (0.4 MB) and
  queried in the browser with SQLite compiled to WebAssembly. It can be installed as an app on
  Windows, Android and iOS.

## The data

The verbs come from [Wiktionary](https://en.wiktionary.org/), as extracted by
[kaikki.org](https://kaikki.org/) (wiktextract) and turned into SQLite by KaikkiVerbs, a separate tool
that builds the same kind of database for Italian, Spanish, Portuguese, French, German and Danish. The
app ships that database as it is (`src/DanskeVerber/wwwroot/data/verbs.sqlite.gz`, a copy of
KaikkiVerbs' `verbs-da.sqlite.gz`).

What the source has, and what it lacks:

- **Simple tenses only.** Infinitive, present, past and imperative, the s-passive of the infinitive,
  present and past, both participles and the verbal noun (*elsken*). The compound tenses and the
  *blive* passive are not there; the app builds them.
- **The auxiliary**, from the participle cell of the Wiktionary table: *have*, *være* or both.
- **The group**, which KaikkiVerbs reads from the past tense: `ede`, `te`, `strong` or `irregular`.
- **2,329 full tables.** That is fewer than for the other languages, because English Wiktionary has
  fewer Danish verbs, and because particle verbs (*dukke op*, *kunne lide*) are written as two words
  and left out.

### What DanskeVerber adds for Danish

`VerbDatabase` and `ConjugationBuilder` add:

- the compound tenses: *har/havde* or *er/var* + participle, *vil* + infinitive, *ville* +
  infinitive, and the perfect forms of the future and conditional;
- the *blive* passive (*bliver, blev, er blevet, var blevet, vil blive* + participle), for verbs that
  have a past s-passive in the source and don't take *være* alone, so that *gå, være, kunne* don't get
  one;
- no past s-passive for the verbs that take only *være* (*gå, visne, eksplodere*). Wiktionary's
  table template builds it for every verb, but *gikkes* or *visnedes* aren't used. The present stays
  (*der gås*);
- deponent verbs (*mødes, synes*), which have only s-forms and are shown as active, with no passive;
- the regular/irregular marking, worked out per verb when it is first shown.

### Regular or irregular?

`RegularConjugator` generates the regular forms of the verb's group: group 2 (`te`) with *-te, -t*,
every other verb with group 1's *-ede, -et*, so the past tense of strong and irregular verbs comes out
red. It includes the regular spelling rules: a double consonant is single at the end of a word and
before *-te/-t* (*glemme → glem!, glemte, glemt*); short verbs ending in a stressed vowel add the
endings to the whole infinitive (*bo → bor, boede, boet, boes*; *befri → befrier*).

| Group | Verbs | Marked irregular |
|-------|------:|-----------------:|
| group 1 (-ede) | 1,598 | 14 |
| group 2 (-te) | 266 | 7 |
| strong | 285 | 281 |
| irregular | 179 | 174 |

The 21 group 1 and 2 verbs with red forms are real exceptions (*sne → sneede*, *ske → skete*) or quirks
of the source table (stress accents in *observére*). 31 deponent verbs (*mødes*) have no marking.

### The database

The KaikkiVerbs schema:

| Table | Holds |
|-------|-------|
| `verb` | infinitive, conjugation class, auxiliary, alternative-form link (`lemma_id`), etymology, Wiktionary URL |
| `form` | one row per form: verb, tense, person (always 0 for Danish), variant, value, note |
| `tense`, `person` | the tenses (Danish and English names) |
| `definition`, `example`, `pronunciation` | senses with their usage labels, example sentences, IPA |
| `meta` | source, date and licence |

It has 21,894 forms and comes to 1.2 MB, or 0.4 MB gzipped. The app inflates it into the in-memory
file system of the WebAssembly runtime and opens it read-only with `Microsoft.Data.Sqlite`.

To update the data, rebuild it with KaikkiVerbs (`download da`, then `build da`) and copy
`data/da/verbs-da.sqlite.gz` over `src/DanskeVerber/wwwroot/data/verbs.sqlite.gz`.

## Run

```powershell
dotnet workload install wasm-tools
dotnet run --project src/DanskeVerber
```

The app then runs at http://localhost:5040. The `wasm-tools` workload is needed because the native
SQLite library is linked into the WebAssembly runtime (`WasmBuildNative`).

## Icons

The app icon (iOS home screen, Windows/Android install via the web app manifest, and the browser
favicon) is drawn by a script into `src/DanskeVerber/wwwroot/icons` and `wwwroot/favicon.ico`:

```powershell
powershell -File tools\make-icons.ps1
```

The README banner (`images/banner.png`) is `tools/banner.html` rendered by headless Edge, using the
app's own stylesheet:

```powershell
powershell -File tools\make-banner.ps1
```

## Version

`Directory.Build.props` sets the version: Major.Minor by hand, and the patch is the GitHub Actions
run number (0 for local builds). The footer shows the version, build time and git commit.

## Deploy

`.github/workflows/deploy.yml` publishes to [GitHub Pages](https://kreaton.github.io/DanskeVerber/) on every
push to `main` (or manually from the Actions tab).

The app has real routes (`/verb/spise`, `/guide`), so the `<base href>` can't be relative: the
workflow sets it to `/DanskeVerber/` and copies `index.html` to `404.html`, so that deep links and reloads
work on GitHub Pages.

## Changelog

See [CHANGELOG.md](https://github.com/kreaton/DanskeVerber/blob/changelog/CHANGELOG.md) for what changed in each deployed version. It is rebuilt from the commit history after every deploy (`.github/workflows/changelog.yml`).

## License & Authorship

The code in this repository is distributed under the terms of the [MIT License](LICENSE).

The verb data (`src/DanskeVerber/wwwroot/data/verbs.sqlite.gz`) comes from
[Wiktionary](https://en.wiktionary.org/), via [kaikki.org](https://kaikki.org/), and is licensed under
[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), not MIT. If you reuse it, credit
Wiktionary and share it under the same licence. The compound tenses, the *blive* passive and the
regular/irregular marking are derived by DanskeVerber.

**AI authorship note:** Most of the source code in this repository was generated with AI coding agents (Claude Code), under my direction and review. Purely AI-generated material may not be eligible for copyright protection in some jurisdictions. To the extent any part of this project is protected by copyright, it is licensed under the MIT License, and the license's warranty and liability disclaimers apply to the project as a whole.

<!-- notices:start -->
### Independent development

DanskeVerber is an independent, personal project developed by Per Hejndorf. It is not affiliated with, endorsed by or sponsored by Microsoft, the Wikimedia Foundation or any other rights holder. Product names and logos are trademarks of their respective owners and are used only to identify the services and tools the project works with.

### Third-party notices and asset provenance

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists every third-party library, data source and online service the project uses, with version, licence, source and whether it was modified. It also records where the icons and images came from and how they are licensed.
<!-- notices:end -->
