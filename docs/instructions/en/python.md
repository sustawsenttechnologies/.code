# Python

Python is a general-purpose language with a large standard library. .code 18 LTS has its own Python compiler: it removes comments and unused code, and packs the modules of your project into a container that starts straight from the file.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Python**. .code 18 LTS downloads the official CPython package for Windows x64 from nuget.org (about 22 MB) and extracts it into the folder above. It does not register Python with Windows or change `PATH`.

An existing Python 3.8 or later is detected and used. .code 18 LTS looks for it in this order:

1. The `CODE18_PYTHON` environment variable, set to the full path of `python.exe`.
2. Python installed by .code 18 LTS.
3. Installations registered in Windows (PEP 514), including those from python.org.
4. The `py` launcher and `PATH`.

## Create a project

[Create a Python app](code18:new/python-console). The template contains `main.py`, which asks for a name and prints a reply.

## Build and run

Press <kbd>F5</kbd>. The program starts from the file you have open, or from `__main__.py`, `main.py` or `app.py`. The container is named after the project folder.

The compiler:

1. Follows the imports from the entry file and packs every module and package that is part of the project folder.
2. Removes comments, docstrings and blank lines, and shortens indentation.
3. Leaves out functions and classes that are never used.

Syntax errors appear in the Error List before anything runs. An exception at run time is linked to the line in the traceback.

The Debug configuration keeps line numbers unchanged, so tracebacks match your source exactly.

### Control what the compiler removes

Code that is reached only through `getattr`, `globals()`, `eval` or similar is detected, and the module that uses it is packed in full. Use these comments when you need more control:

| Comment | Effect |
|---|---|
| `# c18: keep` | On the line that defines a function or class, or the line above it: keep it even if nothing calls it. |
| `# c18: no-shake` | Anywhere in a module: keep everything in that module. |
| `# c18: no-split` | On the line that defines a function, or the line above it: in a `.code18` container, keep the function inside its module instead of loading it on first call. |

### Packages from pip

Only modules inside the project folder are packed. Packages installed with `pip`, such as `requests` or `numpy`, are imported from the Python installation at run time. The computer that runs the program needs the same packages.

## Run on other computers

The container needs **Python 3.8 or later** on the computer that runs it. The Redistributable offers to install Python the first time it is needed.

## Troubleshooting

**ModuleNotFoundError for a package installed with pip.**
The package is installed for a different Python than the one .code 18 LTS uses. Check the version at the top of this page, then run `"{{exe}}" -m pip install <package>`.

**A function is missing at run time.**
The compiler removed it because it found no reference to it. Add `# c18: keep` to the line that defines it.

## Learn more

* [Python tutorial](https://docs.python.org/3/tutorial/)
* [Python standard library](https://docs.python.org/3/library/)
* [Python language reference](https://docs.python.org/3/reference/)
* [Python Package Index](https://pypi.org)
