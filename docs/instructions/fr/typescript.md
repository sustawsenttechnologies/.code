# TypeScript

TypeScript ajoute des types statiques à JavaScript. .code 18 LTS compile le TypeScript en JavaScript avec le compilateur TypeScript natif et exécute le résultat dans Node.js.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **TypeScript**. .code 18 LTS télécharge la version Windows native du compilateur depuis npm (environ 12 Mo) et installe aussi [Node.js](code18:topic/node) pour exécuter les programmes.

## Créer un projet

[Créer une application TypeScript](code18:new/typescript-console). Le modèle contient :

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json` active le mode `strict`, cible ES2022 et utilise la résolution de modules Node.js, avec `rootDir` défini sur `src`.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>.

* **Avec `tsconfig.json`**, .code 18 LTS exécute `tsc -p tsconfig.json` et écrit le JavaScript dans le conteneur. Le programme démarre à partir de `src\main.ts`, `src\index.ts`, `main.ts` ou `index.ts`, ou du fichier ouvert.
* **Sans `tsconfig.json`**, le fichier ouvert est compilé avec `--strict --target es2022 --module nodenext`.

Les erreurs de type s'affichent dans la Liste d'erreurs avec leur code, par exemple `TS2322`, et arrêtent la compilation.

> **Remarque** Si le dossier contient aussi `package.json`, il est compilé comme projet [Node.js](code18:topic/node). Ajoutez un script `build` qui exécute `tsc` et définissez `main` sur le fichier compilé.

## Exécuter sur d'autres ordinateurs

Le conteneur contient du JavaScript et a besoin de **Node.js** sur l'ordinateur qui l'exécute. Le Redistributable propose de l'installer la première fois qu'il est nécessaire.

## Dépannage

**Cannot find name 'process' or 'require'.**
Installez les définitions de types Node.js dans un projet avec `package.json` (`npm install --save-dev @types/node`) ou utilisez `import` avec les modules `node:`.

**TS5110: Option 'module' must be set to 'NodeNext'.**
Définissez `module` et `moduleResolution` sur `nodenext` dans `tsconfig.json`.

## En savoir plus

* [Manuel TypeScript](https://www.typescriptlang.org/docs/handbook/intro.html)
* [Référence de tsconfig](https://www.typescriptlang.org/tsconfig/)
* [TypeScript avec Node.js](https://nodejs.org/learn/typescript/introduction)
