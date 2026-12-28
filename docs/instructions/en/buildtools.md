# .code 18 Build Tools

.code 18 Build Tools build and run .code 18 LTS projects without the editor. They contain the `dotcode` compiler and two command lines that have every installed language ready. Build Tools are installed for all users in `C:\Program Files\.code 18 Build Tools`.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Installation and updates

Select **Install** at the top of this page, or **Tools > Languages and Tools** and check **.code 18 Build Tools**. Setup offers them on its **Languages and tools** page as well.

When a newer build is published, **Languages and Tools** shows it next to the installed version. From a command line:

```
dotcode buildtools status
dotcode buildtools update
```

Several versions can stay installed side by side: `dotcode buildtools use <version>` switches between them.

## Start menu

The **.code 18 Build Tools** folder in the Start menu has two shortcuts:

| Shortcut | What it opens |
|---|---|
| **.code 18 Build Tools Command Prompt** | Command Prompt with every installed language on `PATH`. |
| **.code 18 Build Tools PowerShell** | PowerShell with every installed language on `PATH`. |

## Commands you use most

| Command | What it does |
|---|---|
| `help` | Lists every command. `help <command>` shows its options and examples. |
| `new <template> <name>` | Creates a project from a template. |
| `build` | Builds the project in the current folder. `build --code` also packs it into a `.code` file. |
| `run <program>` | Runs a `.code` or `.code18` program in this window. |
| `watch --run` | Builds and runs the project again every time a file changes. |
| `doctor` | Checks Build Tools, every language, `PATH` and Windows settings, and says what to fix. |
| `versions` | Shows every installed language with its version. |

## Removing Build Tools

Remove **.code 18 Build Tools** in **Apps & features** in Windows Settings, or type `dotcode buildtools uninstall`. The languages installed by .code 18 LTS stay.

If a Start menu shortcut of Build Tools is missing, run **Repair** in .code 18 LTS Setup.
