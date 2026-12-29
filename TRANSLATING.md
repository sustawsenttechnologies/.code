# Translating .code 18 LTS

> The texts of LTS stay as they were released. Translations are made for the regular .code 18: the edit
> links below open its files in the branch `main`.

Each interface language of .code 18 is one file in the [languages](languages) folder. You can translate in the browser
on GitHub; you do not need to install anything. Every change is reviewed and ships with the next release of .code 18.

## Languages

<!-- languages:start -->
| Language | In English | Code | Progress | |
|---|---|---|---|---|
| Dansk | Danish | `da-DK` | 41%, 486 missing | [File](languages/da-DK.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/da-DK.json) |
| Deutsch (Schweiz) | German (Switzerland), variant of de-DE | `de-CH` | 88% | [File](languages/de-CH.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/de-CH.json) |
| Deutsch (Deutschland) | German (Germany) | `de-DE` | 88%, 93 missing | [File](languages/de-DE.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/de-DE.json) |
| English (United Kingdom) | English (United Kingdom), variant of en-US | `en-GB` | 100% | [File](languages/en-GB.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/en-GB.json) |
| English (United States) | English (United States) (source) | `en-US` | 100% | [File](languages/en-US.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/en-US.json) |
| Español (España) | Spanish (Spain) | `es-ES` | 88%, 93 missing | [File](languages/es-ES.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/es-ES.json) |
| Español (México) | Spanish (Mexico), variant of es-ES | `es-MX` | 88% | [File](languages/es-MX.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/es-MX.json) |
| Français (Suisse) | French (Switzerland), variant of fr-FR | `fr-CH` | 88% | [File](languages/fr-CH.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/fr-CH.json) |
| Français (France) | French (France) | `fr-FR` | 88%, 93 missing | [File](languages/fr-FR.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/fr-FR.json) |
| Italiano (Italia) | Italian (Italy) | `it-IT` | 88%, 93 missing | [File](languages/it-IT.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/it-IT.json) |
| 日本語 | Japanese | `ja-JP` | 88%, 93 missing | [File](languages/ja-JP.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/ja-JP.json) |
| 한국어 | Korean | `ko-KR` | 88%, 93 missing | [File](languages/ko-KR.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/ko-KR.json) |
| Norsk bokmål | Norwegian Bokmål | `nb-NO` | 41%, 486 missing | [File](languages/nb-NO.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/nb-NO.json) |
| Nederlands | Dutch | `nl-NL` | 88%, 93 missing | [File](languages/nl-NL.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/nl-NL.json) |
| Polski | Polish | `pl-PL` | 100% | [File](languages/pl-PL.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/pl-PL.json) |
| Português (Brasil) | Portuguese (Brazil) | `pt-BR` | 88%, 93 missing | [File](languages/pt-BR.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/pt-BR.json) |
| Português (Portugal) | Portuguese (Portugal), variant of pt-BR | `pt-PT` | 88% | [File](languages/pt-PT.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/pt-PT.json) |
| Русский | Russian | `ru-RU` | 88%, 93 missing | [File](languages/ru-RU.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/ru-RU.json) |
| Svenska | Swedish | `sv-SE` | 41%, 486 missing | [File](languages/sv-SE.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/sv-SE.json) |
| Türkçe | Turkish | `tr-TR` | 88%, 93 missing | [File](languages/tr-TR.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/tr-TR.json) |
| 中文（简体） | Chinese (Simplified) | `zh-CN` | 88%, 93 missing | [File](languages/zh-CN.json) · [Edit](https://github.com/sustawsenttechnologies/.code/edit/main/languages/zh-CN.json) |
<!-- languages:end -->

The table is updated with every release. Progress counts the texts of English (United States), the source language.

## How to translate

1. Sign in to GitHub and click **Edit** next to your language. GitHub opens the file in its editor. If you cannot
   write to this repository, GitHub makes a copy of it (a fork) for you; this is free.
2. Change only the text on the right of each line, for example
   `"setup.install": "_Install"` becomes `"setup.install": "_Instaluj"`. Do not change the key on the left.
3. Click **Commit changes**, then **Propose changes**, then **Create pull request**. Write in a sentence what you changed.

You can translate a few texts at a time. Texts that are not translated yet are shown in English.

## Rules

- Keep placeholders such as `{0}` and `{1}`. They are replaced with numbers, names and sizes.
- The underscore marks the access key (Alt + letter): `"_Install"`. Keep one underscore before a letter of your word.
- Keep product names as they are: `.code 18`, `Aero`, `Liquid Glass`, `GitHub`, `Python`, `Node.js` and others.
- Plural texts end with `.one`, `.few`, `.many` or `.other`. Add the forms your language uses.
- Keep the file valid JSON: every line except the last one in a block ends with a comma, and quotes inside a text are
  written as `\"`.

## Regional variants

A regional variant, such as `en-GB` or `pt-PT`, only lists what differs from its base language. Its `meta` block names
the base (`"base": "en-US"`) and can replace parts of words everywhere (`"replace": { "license": "licence" }`).

## Instructions pages

The guides for each language and tool are in [docs/instructions](docs/instructions), one folder per language
(`en`, `pl`, `de` and so on). Copy the English file into your folder and translate it. Keep `{{placeholders}}`,
commands and file names unchanged.

## A new language

Open an issue with the [New language](../../issues/new?template=language.yml) form. A new language needs a file in
`languages` and an entry in the list of languages of .code 18; it is added once its texts are translated.
