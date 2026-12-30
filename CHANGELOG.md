# Changelog of .code 18 LTS (Long-Term Support)

Each release of .code 18 LTS is listed here. The section of a version is published with its GitHub release and shown by Setup under "What's new". LTS is designed for computers and environments where features and functionality must not change over time. Every version of LTS (18.1.23, for example) receives security updates and minor fixes until the end of its support; each of them raises the fourth number (18.1.23.1). A new version of LTS is a release of its own with its own support period, and moving to it is optional. The changes of the regular .code 18, up to 18.1.23 all part of LTS, are in [its own changelog](https://github.com/sustawsenttechnologies/.code/blob/main/CHANGELOG.md).

## 18.1.23.2 LTS

A security update. The whole of LTS was reviewed for security, and every problem found was fixed. No misuse of these problems is known. Installing this update is recommended for everyone.

- Setup and updates are better protected against files that other programs put in their place, also in an installation for all users.
- An update, and every language Setup downloads, is installed only after its checksum or the signature of its publisher was checked.
- `.code` and `.code18` files that are damaged or were manipulated are handled safely.
- The code editor, Terminal and Instructions are closed off from the internet and from other pages.
- The editor asks before Git works in a repository whose own settings or hooks start other programs. Cloned repositories normally have none.
- DOMPurify, a component of the code editor, was updated from 3.1.7 to 3.5.2 because of known vulnerabilities.

Features and functionality are unchanged.

## 18.1.23.1 LTS

Every version of LTS is now serviced on its own, with its own support period.

- Update stays within the installed version of LTS. LTS 18.1.23 is updated to 18.1.23.1, 18.1.23.2 and so on, and never to a newer version of LTS on its own.
- When a new version of LTS is released, Update shows it separately, with its end of support and what is new. Moving to it is optional: the installed version keeps receiving its updates until its own support ends. Settings, projects, languages and tools are kept.
- Besides security updates, LTS now also receives minor fixes. Neither changes features or functionality.
- Setup and Repair show until when the installed version is supported. After that day LTS keeps working; Settings, Repair and Update then say that its support has ended.

LTS 18.1.23 is supported until November 14, 2028, as before.

## 18.1.23 LTS

The first release of .code 18 LTS. It contains everything of the regular .code 18 18.1.23 and is designed for computers and environments where features and functionality must not change over time.

### An edition of its own

- LTS is a separate product with its own Setup (`Code18LTSSetup.exe`), folder, settings, Start menu entry and entry in the installed apps. The start page, Settings and Setup show the edition.
- LTS runs on .NET 11, which gets security fixes from Microsoft until November 14, 2028. When the .NET 11 Desktop Runtime is missing, Windows offers to install it. The regular .code 18 stays on .NET 8.
- LTS and the regular .code 18 can be installed on one computer at the same time. Neither is turned into the other. Both are in "Open with" and in the right-click menu of Explorer; the one installed first stays the default program for `.code`, `.code18` and `.txt18` files, and when it is uninstalled, the other one takes over.
- Uninstall removes only what belongs to LTS. The regular .code 18 stays complete, with its languages. Swift, which is installed once for both, is removed together with the last edition that uses it.

### Updates

- Setup > Update, Check for updates and Repair use only LTS releases. The regular releases are never offered or installed.
- LTS receives security updates. It does not receive the feature updates of the regular .code 18.
- LTS 18.1.23 receives security updates until November 14, 2028. Settings shows the date.
- An update raises a fourth number: 18.1.23.1, 18.1.23.2 and so on.
- The list of changes in LTS shows only LTS releases.
- .code 18 Build Tools (dotcode) have no LTS edition. LTS installs and updates the same ones as the regular .code 18, and they find the languages installed by LTS.

### Extensions only for LTS

- Dependency Security finds known vulnerabilities in the packages of a project (npm, NuGet, PyPI, Cargo, Go, Maven, Composer, RubyGems and Pub), shows the version that fixes them, and writes a report and an SBOM in CycloneDX format. The check starts only when you ask for it and sends only the names and versions of the packages to the open OSV database.
- Support Dates shows until when the languages, runtimes, frameworks and container images a project is made for get security fixes, and which version to move to.
- Secret Scan finds passwords, private keys and access tokens in the files of a project, without the internet, and looks again at every file you save. What it finds is shown only in part.
- The Extensions window has the filter Only for LTS and the category Security. Git, HTTP Client and Markdown Preview are there too. The regular .code 18 does not install extensions made for LTS, also not from a file.
