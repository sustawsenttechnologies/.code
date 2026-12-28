# Swift

Swift est un langage généraliste d'Apple, développé en open source sur swift.org. La chaîne d'outils pour Windows comprend le compilateur, Swift Package Manager et Foundation, et compile les programmes en exécutables natifs.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Swift**. .code 18 LTS télécharge la dernière version depuis swift.org (environ 2 Go) et exécute son programme d'installation pour votre compte utilisateur, dans `%LocalAppData%\Programs\Swift`. Une fois installé, Swift occupe environ 5 Go.

Swift lie les programmes avec l'éditeur de liens de Microsoft : il a donc besoin de **MSVC Build Tools** et du Windows SDK. .code 18 LTS les installe d'abord s'ils manquent.

Un Swift déjà installé (depuis swift.org, winget ou le programme d'installation de Swift) est détecté et utilisé.

## Créer un projet

Deux modèles sont disponibles :

* [Application console](code18:new/swift-console) : un seul `main.swift`, compilé avec `swiftc`.
* [Package Swift](code18:new/swift-package) : un package compilé avec Swift Package Manager :

```
Package.swift
Sources\<Nom>\main.swift
.gitignore
```

Ajoutez des packages sous `dependencies` dans `Package.swift`. Swift Package Manager les télécharge à la compilation suivante.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. .code 18 LTS :

1. Exécute `swift build` quand le dossier contient `Package.swift`, et prend le produit exécutable qui y est indiqué.
2. Sinon, compile tous les fichiers `.swift` du dossier avec `swiftc` en un seul programme. Le programme démarre dans `main.swift` ou dans le type marqué `@main`.
3. Ajoute au conteneur les bibliothèques du runtime Swift utilisées par le programme (`swiftCore.dll`, `Foundation.dll` et d'autres).

Les compilations Release sont optimisées (`-O`). Les compilations Debug conservent les informations de débogage : un plantage indique le fichier et la ligne.

Les erreurs du compilateur apparaissent dans la Liste d'erreurs. Une erreur fatale à l'exécution, comme un index hors limites, renvoie à la ligne qui l'a causée.

## Exécuter sur d'autres ordinateurs

Le conteneur inclut le runtime Swift : l'autre ordinateur n'a besoin que du Redistributable. Les programmes qui importent Foundation sont plus volumineux, car Foundation embarque ses données Unicode.

## En savoir plus

* [Documentation Swift](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)
