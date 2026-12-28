# Deno

Deno est un runtime JavaScript et TypeScript qui intègre la vérification des types, le formatage et les tests. Il exécute le TypeScript directement, sans étape de compilation séparée.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Deno**. .code 18 LTS télécharge la dernière version pour Windows x64 depuis GitHub (environ 45 Mo) et la vérifie avec la somme SHA-256 publiée.

## Créer un projet

[Créer une application Deno](code18:new/deno-app). Le modèle contient `deno.json` et `main.ts`, qui demande un nom avec `prompt()` et écrit une réponse.

Importez des packages depuis JSR ou npm avec un spécificateur, par exemple :

```ts
import { assertEquals } from "jsr:@std/assert";
```

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. Un dossier avec `deno.json` ou `deno.jsonc` est compilé comme projet Deno. .code 18 LTS :

1. Exécute `deno check` sur le fichier d'entrée pour signaler les erreurs de type.
2. Copie les fichiers du projet dans le conteneur.

Le fichier d'entrée est le fichier ouvert, ou le premier parmi `main.ts`, `mod.ts`, `src\main.ts` et `main.js`.

Les erreurs de type s'affichent dans la Liste d'erreurs avec leur code et leur emplacement.

> **Important** Les programmes s'exécutent avec `deno run -A`, qui accorde toutes les autorisations (fichiers, réseau, environnement et sous-processus). N'exécutez que des conteneurs provenant de sources de confiance.

## Exécuter sur d'autres ordinateurs

Le conteneur a besoin de **Deno** sur l'ordinateur qui l'exécute. Le Redistributable propose de l'installer la première fois qu'il est nécessaire. Les imports distants sont téléchargés et mis en cache à la première exécution.

## En savoir plus

* [Documentation de Deno](https://docs.deno.com)
* [Bibliothèque standard Deno (JSR)](https://jsr.io/@std)
* [Autorisations](https://docs.deno.com/runtime/fundamentals/security/)
