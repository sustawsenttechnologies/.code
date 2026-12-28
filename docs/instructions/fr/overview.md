# Bien démarrer avec .code 18 LTS

.code 18 LTS compile un projet avec le compilateur propre au langage et écrit des fichiers de programme ordinaires dans `bin\<configuration>` (Python s'exécute à partir de ses fichiers `.py`). Si vous choisissez **.code18** ou **.code** au lieu de **Natif** dans la barre d'outils, le résultat est en plus empaqueté dans un seul fichier qui s'exécute par un double-clic sur tout ordinateur où le .code 18 Redistributable est installé.

Cette page explique le déroulement d'une compilation, l'usage des deux formats de conteneur et où trouver les instructions de chaque langage.

## Créer votre premier projet

1. Sélectionnez **Fichier > Nouveau projet** (<kbd>Ctrl</kbd>+<kbd>Maj</kbd>+<kbd>N</kbd>).
2. Choisissez un modèle. Un modèle qui affiche **Nécessite ...** a besoin d'un langage ou d'un outil qui n'est pas encore installé ; sélectionnez **Installer maintenant** pour l'ajouter.
3. Saisissez un nom et un emplacement, puis sélectionnez **Créer**.
4. Appuyez sur <kbd>F5</kbd> pour compiler et exécuter.

Le programme s'exécute dans la fenêtre **Sortie**. Tapez dans la ligne de saisie en bas de la fenêtre pour envoyer du texte au programme.

[Créer une application console C#](code18:new/csharp-console) · [Créer un programme Rust](code18:new/rust-console) · [Créer un programme C++](code18:new/cpp-console)

## Déroulement d'une compilation

Lors de la compilation, .code 18 LTS examine les fichiers du dossier du projet et choisit un compilateur :

| Fichiers dans le dossier | Compilateur .code 18 LTS | Outil exécuté |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` ou `main.zig` | Zig | `zig build` ou `zig build-exe` |
| `*.c`, `*.cpp` | C et C++ | MSVC `cl`, Clang ou `zig cc` |
| `package.json` | Node.js ou Electron | `node --check`, et `npm run build` si le projet a un script de compilation |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` ou `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` et `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | compilateur Python de .code 18 LTS |
| `*.php`, `*.rb` | PHP, Ruby | vérification de la syntaxe avec `php -l` ou `ruby -wc` |

Les erreurs et avertissements du compilateur s'affichent dans la **Liste d'erreurs**. Double-cliquez sur une entrée pour accéder à la ligne.

Le conteneur est écrit dans `bin\Release` ou `bin\Debug` dans le dossier du projet, selon la configuration choisie dans la barre d'outils.

> **Remarque** Si la barre d'état affiche un langage inattendu, ouvrez le dossier du projet lui-même plutôt qu'un dossier parent. .code 18 LTS compile le dossier qui contient le fichier de projet.

## Choisir un format de conteneur

Choisissez le format dans la barre d'outils, à côté de la configuration.

| Format | Utilisation |
|---|---|
| `.code18` | Compilations quotidiennes. Les programmes Python chargent chaque fonction lors de son premier appel, ce qui accélère le démarrage des gros programmes. Les autres programmes sont compressés pour la vitesse. |
| `.code` | Distribution. Compressé pour obtenir le fichier le plus petit. |

Les deux formats contiennent le même programme et s'exécutent de la même façon. À la première exécution d'un conteneur d'application, le Redistributable le décompresse une fois dans un cache ; les exécutions suivantes démarrent directement depuis le cache.

## Debug et Release

| Configuration | Ce qui change |
|---|---|
| Release | Les compilateurs optimisent le programme. Aucune information de débogage n'est incluse. |
| Debug | Les optimisations sont désactivées et les informations de débogage sont conservées, afin que les messages d'erreur et les traces de pile pointent vers les bonnes lignes. |

## Exécuter des programmes sur d'autres ordinateurs

Envoyez le fichier `.code` ou `.code18`. Sur l'autre ordinateur, installez le .code 18 Redistributable et double-cliquez sur le fichier.

Les programmes compilés en code natif n'ont besoin de rien d'autre. Les autres ont besoin de leur runtime. S'il manque un runtime, le Redistributable indique lequel et propose de l'installer.

| Langage | Ce dont l'autre ordinateur a besoin |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | Rien |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno ou Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python, PHP ou Ruby |

## Langages et outils

Chaque langage a sa propre page dans Instructions. Sélectionnez un langage dans la liste de gauche ou ouvrez l'un de ceux-ci :

* Bureau Windows : [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* Code natif : [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript et web : [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* Scripts : [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Plateforme Java : [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* Multiplateforme : [Dart](code18:topic/dart)

Pour ajouter ou supprimer des langages, sélectionnez **Outils > Langages et outils**. [Ouvrir Langages et outils](code18:tools)

Les outils téléchargés par .code 18 LTS sont enregistrés dans :

```
{{toolchains}}
```

Les outils déjà installés sur cet ordinateur sont détectés et utilisés là où ils se trouvent. Après avoir installé un outil en dehors de .code 18 LTS, sélectionnez **Outils > Détecter à nouveau les outils installés**.

## Raccourcis clavier

| Raccourci | Commande |
|---|---|
| <kbd>F5</kbd> | Compiler et exécuter |
| <kbd>F6</kbd> ou <kbd>Ctrl</kbd>+<kbd>Maj</kbd>+<kbd>B</kbd> | Compiler |
| <kbd>Maj</kbd>+<kbd>F5</kbd> | Arrêter |
| <kbd>Ctrl</kbd>+<kbd>Maj</kbd>+<kbd>N</kbd> | Nouveau projet |
| <kbd>Ctrl</kbd>+<kbd>Maj</kbd>+<kbd>O</kbd> | Ouvrir un dossier |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | Instructions |
| <kbd>F1</kbd> | Palette de commandes de l'éditeur |
