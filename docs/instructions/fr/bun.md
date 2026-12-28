# Bun

Bun réunit un runtime, un gestionnaire de packages et un bundler JavaScript et TypeScript dans un seul exécutable. Il exécute le TypeScript directement et démarre rapidement.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Bun**. .code 18 LTS télécharge la dernière version pour Windows x64 depuis GitHub (environ 45 Mo) et la vérifie avec la somme SHA-256 publiée.

## Créer un projet

[Créer une application Bun](code18:new/bun-app). Le modèle contient :

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml` marque le dossier comme projet Bun. Sans lui, un dossier avec `package.json` est compilé comme projet [Node.js](code18:topic/node).

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. Un dossier avec `bunfig.toml`, `bun.lock` ou `bun.lockb` est compilé comme projet Bun. .code 18 LTS :

1. Exécute `bun build <entry> --target=bun` pour signaler les erreurs de syntaxe et d'import. Le bundle produit est ignoré.
2. Copie les fichiers du projet dans le conteneur.
3. Installe les dépendances de production avec `bun install --production` si `package.json` en contient.

Le fichier d'entrée est le fichier ouvert, le champ `module` ou `main` de `package.json`, ou `index.ts`. Le programme s'exécute avec `bun run <entry>`.

## Exécuter sur d'autres ordinateurs

Le conteneur a besoin de **Bun** sur l'ordinateur qui l'exécute. Le Redistributable propose de l'installer la première fois qu'il est nécessaire.

## En savoir plus

* [Documentation de Bun](https://bun.sh/docs)
* [API Bun](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)
