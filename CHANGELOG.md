# Changelog of .code 18 LTS (Long-Term Support)

Each release of .code 18 LTS is listed here. The section of a version is published with its GitHub release and shown by Setup under "What's new". LTS gets security fixes and, once in a while, a very large update or one that changes the whole system. The changes of the regular .code 18, up to 18.1.23 all part of LTS, are in [its own changelog](https://github.com/sustawsenttechnologies/.code/blob/main/CHANGELOG.md).

## 18.1.23 LTS

The first release of .code 18 LTS. It has everything of the regular .code 18 18.1.23. From now on it changes rarely: it gets security fixes and, once in a while, a very large update.

### An edition of its own

- LTS is a separate product with its own Setup (`Code18LTSSetup.exe`), folder, settings, Start menu entry and entry in the installed apps. The start page, Settings and Setup show the edition.
- LTS runs on .NET 11, which gets security fixes from Microsoft until November 14, 2028. When the .NET 11 Desktop Runtime is missing, Windows offers to install it. The regular .code 18 stays on .NET 8.
- One edition cannot be changed into another. When the regular .code 18 is installed, Setup says so and opens its uninstaller; once it is gone, the installation of LTS goes on. Changing back works the same way: uninstall LTS, then install the regular .code 18.
- Your projects, their Local History and, with "Keep the languages and tools", the installed languages are there again after changing the edition.
- Uninstall removes only what belongs to LTS. Setup files of the regular .code 18 stay.

### Updates

- Setup > Update, Check for updates and Repair use only LTS releases. The regular releases are never offered or installed.
- The smaller releases of the regular .code 18 do not come to LTS one by one. LTS is brought up to date only for very large updates or ones that change the whole system.
- A security fix raises a fourth number: 18.1.23.1, 18.1.23.2 and so on. A very large update takes the number of the regular version it is based on.
- The list of changes in LTS shows only LTS releases.
- .code 18 Build Tools (dotcode) have no LTS edition. LTS installs and updates the same ones as the regular .code 18, and they find the languages installed by LTS.

### Extensions only for LTS

- Dependency Security finds known vulnerabilities in the packages of a project (npm, NuGet, PyPI, Cargo, Go, Maven, Composer, RubyGems and Pub), shows the version that fixes them, and writes a report and an SBOM in CycloneDX format. The check starts only when you ask for it and sends only the names and versions of the packages to the open OSV database.
- Support Dates shows until when the languages, runtimes, frameworks and container images a project is made for get security fixes, and which version to move to.
- Secret Scan finds passwords, private keys and access tokens in the files of a project, without the internet, and looks again at every file you save. What it finds is shown only in part.
- The Extensions window has the filter Only for LTS and the category Security. Git, HTTP Client and Markdown Preview are there too. The regular .code 18 does not install extensions made for LTS, also not from a file.
