# MSVC Build Tools

MSVC est le compilateur C et C++, l'éditeur de liens et le Windows SDK de Microsoft. .code 18 LTS l'utilise pour compiler les programmes C et C++, y compris les applications de bureau Win32. Rust utilise aussi l'éditeur de liens MSVC lorsqu'il est installé, et [Swift](code18:topic/swift) en a besoin pour lier ses programmes.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **MSVC Build Tools**. .code 18 LTS lance Visual Studio Installer avec la charge de travail **Développement Desktop en C++** et ses composants recommandés.

* Le téléchargement fait environ 2,6 Go et occupe environ 7 Go sur le disque.
* Les Build Tools sont installés pour tous les utilisateurs. Windows demande une autorisation d'administrateur.
* Les Build Tools sont soumis aux termes du contrat de licence de Visual Studio, que vous acceptez dans Visual Studio Installer.

Si Visual Studio 2017 ou ultérieur est déjà installé avec la charge de travail C++, son compilateur est détecté et utilisé.

> **Conseil** Si vous n'avez besoin que de compiler de petits programmes C ou C++, [LLVM / Clang (MinGW)](code18:topic/llvm-mingw) est un téléchargement bien plus léger et compile les mêmes modèles.

## Créer un projet

| Modèle | Contenu |
|---|---|
| [Application console (C++)](code18:new/cpp-console) | `main.cpp`, qui lit une ligne et écrit une réponse |
| [Application de bureau Windows (C++)](code18:new/cpp-win32) | `main.cpp` avec `wWinMain`, une classe de fenêtre et une boucle de messages |
| [Application console (C)](code18:new/c-console) | `main.c` |

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. .code 18 LTS compile tous les fichiers `.c` et `.cpp` du dossier du projet et de ses sous-dossiers en un seul programme :

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* Les fichiers C++ sont compilés en C++20 et les fichiers C en C17. Les fichiers sources sont lus en UTF-8.
* Le runtime C est lié statiquement (`/MT`) : le programme n'a pas besoin du Visual C++ Redistributable.
* Un programme avec `WinMain` ou `wWinMain` est lié comme application Windows (`/SUBSYSTEM:WINDOWS`). `wWinMain` et `wmain` définissent aussi `UNICODE` et `_UNICODE`.
* `user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32` et `uuid` sont liés automatiquement.
* La configuration Debug utilise `/Od /Zi`.

Les erreurs du compilateur, comme `C2065`, et de l'éditeur de liens, comme `LNK2019`, s'affichent dans la Liste d'erreurs.

Si plusieurs compilateurs C et C++ sont installés, .code 18 LTS utilise d'abord MSVC, puis Clang, puis Zig.

## Exécuter sur d'autres ordinateurs

Le programme est un exécutable Windows natif avec le runtime C intégré. L'autre ordinateur n'a besoin que du Redistributable.

## Dépannage

**LNK2019: unresolved external symbol.**
La fonction est déclarée mais n'est définie dans aucun fichier source, ou elle se trouve dans une bibliothèque qui n'est pas liée. Ajoutez une ligne `#pragma comment(lib, "name.lib")` pour les autres bibliothèques Windows.

**C1083: Cannot open include file.**
Les fichiers d'en-tête doivent se trouver dans le dossier du projet ou dans le Windows SDK. Utilisez un chemin relatif au fichier source dans `#include "..."`.

**Le programme affiche des caractères illisibles.**
Enregistrez les fichiers sources en UTF-8 (valeur par défaut dans .code 18 LTS) et appelez `SetConsoleOutputCP(CP_UTF8)` avant d'afficher du texte non ASCII.

## En savoir plus

* [C++ dans Visual Studio](https://learn.microsoft.com/cpp/)
* [Référence du langage C](https://learn.microsoft.com/cpp/c-language/)
* [Programmation de bureau Win32](https://learn.microsoft.com/windows/win32/)
* [Options du compilateur](https://learn.microsoft.com/cpp/build/reference/compiler-options)
