# Security policy of .code 18 LTS (Long-Term Support)

## Supported versions

| Version | Security updates |
|---|---|
| The latest release of .code 18 LTS 18.1.23 | Yes, until November 14, 2028 |
| Earlier releases of .code 18 LTS | No, update to the latest one |

A security update is released separately, as soon as it is ready, with a fourth version number (18.1.23.1, 18.1.23.2 and so on). It
contains security fixes only and does not change features or functionality. Setup installs it at any time
(**.code 18 LTS Setup > Update**).

The end date is subject to change; the current one is in the [lifecycle table](README.md#lifecycle).

The regular .code 18 has [its own security policy](https://github.com/sustawsenttechnologies/.code/security/policy).

## Reporting a vulnerability

Please report security problems privately, not in a public issue:

1. Open the [Security tab](https://github.com/sustawsenttechnologies/.code/security) of this repository.
2. Choose **Report a vulnerability** and describe the problem, the affected version (with the word LTS) and how to
   reproduce it.

You will get an answer within 7 days. When the problem is confirmed, a fixed release is published as soon as possible
and the report is credited in the release notes unless you prefer otherwise.

## Scope

In scope: Setup (`Code18LTSSetup.exe`), the .code 18 LTS editor, the runtime, the extensions of .code 18 and the files they
install. .code 18 Build Tools (`dotcode`) are shared by both editions and are fixed in the regular .code 18.
Problems in third-party components (listed in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)) and in the languages
and tools that Setup downloads from their publishers should be reported to those projects.

See also the [code signing policy](README.md#code-signing-policy) and the [privacy policy](README.md#privacy-policy).
