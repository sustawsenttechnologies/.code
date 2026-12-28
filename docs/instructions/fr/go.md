# Go

Go est un langage compilé de Google, avec une syntaxe simple, des compilations rapides et une vaste bibliothèque standard. Les programmes Go sont compilés en un seul exécutable natif.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Go**. .code 18 LTS télécharge l'archive officielle pour Windows x64 depuis go.dev (environ 80 Mo) et l'extrait dans le dossier indiqué ci-dessus. `GOROOT` et `PATH` ne sont pas modifiés pour le reste du système.

Une installation de Go dans `C:\Program Files\Go` ou dans le `PATH` est détectée et utilisée.

## Créer un projet

[Créer un module Go](code18:new/go-console). Le modèle contient :

```
go.mod
main.go
.gitignore
```

Le nom du module dans `go.mod` devient le nom du programme. Ajoutez des dépendances avec une ligne `import` et une ligne `require` dans `go.mod`, ou exécutez `go get` dans un terminal dans le dossier du projet.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. .code 18 LTS exécute :

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

avec `CGO_ENABLED=0` dans `bin\Release` (empaqueté dans `<name>.code18` lorsque cette sortie est sélectionnée).

* `-trimpath` supprime du programme les noms des dossiers locaux.
* `-ldflags="-s -w"` omet la table des symboles dans les compilations Release. La configuration Debug la conserve.
* Les modules indiqués dans `go.mod` sont téléchargés lors de la première compilation.

Les erreurs du compilateur s'affichent dans la Liste d'erreurs avec le fichier, la ligne et la colonne. Un panic à l'exécution affiche le fichier et la ligne de l'appel en échec.

Un fichier `.go` isolé sans `go.mod` est compilé avec `go build <file>`.

## Exécuter sur d'autres ordinateurs

Les programmes Go sont des exécutables natifs. L'autre ordinateur n'a besoin que du Redistributable.

## Dépannage

**go: cannot find main module.**
Ouvrez le dossier qui contient `go.mod`, pas un dossier parent.

**Les packages qui utilisent cgo ne se compilent pas.**
cgo est désactivé pour que les programmes n'aient besoin ni d'un compilateur C ni de DLL du runtime C. Utilisez un package écrit uniquement en Go.

## En savoir plus

* [A Tour of Go](https://go.dev/tour/)
* [Documentation de Go](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [Bibliothèque standard](https://pkg.go.dev/std)
