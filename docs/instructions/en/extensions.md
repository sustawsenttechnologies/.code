# Extensions

Extensions add tools, languages, colour themes and snippets to the .code 18 LTS editor. Open them with **Extensions > Manage Extensions** or <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>X</kbd>.

## Installing an extension

1. Open **Extensions > Manage Extensions**.
2. Find the extension with the search box and the two filters (installed, updates, category).
3. Select **Install** and read what the extension will be able to do.

It works at once; .code 18 LTS does not have to start again. When a newer version is published, the button becomes **Update**.

**Install from file** installs a `.code18ext` file you got from someone else. Such a file is not checked by the extension list, so install it only when you trust its author.

## What an extension may do

Each extension runs in an isolated page. It cannot reach your files, programs or the internet unless you accepted that when you installed it. An update that asks for more asks you again.

| Access | What it means |
|---|---|
| Open file | Read and change the file in the editor. |
| Project | Read, or also change, the files of the open project. Never files outside it. |
| Internet | Send and receive data, for all addresses or only the ones listed. |
| Programs | Run the programs it names, for example `git`. |

> [!WARNING]
> An extension that may run programs can do what that program can do with your rights. Look at who made it.

## Using extensions

Every extension has its own entry in the **Extensions** menu with its commands and its panel. Commands can also be in the right-click menu of the code and of the project explorer, and in Quick Launch (<kbd>Ctrl</kbd>+<kbd>Q</kbd>). Colour themes are in **View > Editor Theme**.

## Turning off and removing

**Turn off** keeps the extension without running it. **Remove** deletes it with everything it saved. If an extension is damaged, run **Repair** in .code 18 LTS Setup.

## Extensions of .code 18 LTS

| Extension | What it adds |
|---|---|
| **Git** | Changes, staging, commits, branches, pull and push, history and comparison. Needs Git for Windows. <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>G</kbd> |
| **HTTP Client** | Sends requests to an API from a panel or from `.http` files. <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>R</kbd> sends the request at the cursor. |
| **Markdown Preview** | Shows a `.md` file as it will look while you type. <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>V</kbd> |

## Extensions only for LTS

The Extensions window of .code 18 LTS also has extensions that the regular .code 18 does not offer. Select the filter **Only for LTS** to see them. Other new extensions of the regular .code 18 do not appear in LTS.

| Extension | What it adds |
|---|---|
| **Dependency Security** | Finds known vulnerabilities in the packages of a project (npm, NuGet, PyPI, Cargo, Go, Maven, Composer, RubyGems, Pub), shows the version that fixes them and writes an SBOM in CycloneDX. |
| **Support Dates** | Shows until when the languages, runtimes, frameworks and container images of a project get security fixes, and which version to move to. |
| **Secret Scan** | Finds passwords, private keys and access tokens in the files of a project before they reach a repository. Works without the internet and looks again at every file you save. |

## Making your own

An extension is a folder with `extension.json` and JavaScript. .code 18 Build Tools create a working example and pack it:

```
dotcode extension new me.my-extension
dotcode extension pack my-extension
```

Install the `.code18ext` file with **Install from file**. The format, the API and how to add an extension to the list are described in `extensions/README.md` of the [.code 18 repository](https://github.com/sustawsenttechnologies/.code/tree/lts/extensions).
