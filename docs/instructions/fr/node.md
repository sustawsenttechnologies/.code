# Node.js

Node.js exécute du JavaScript en dehors du navigateur. .code 18 LTS l'utilise pour vérifier et exécuter les programmes JavaScript, pour exécuter `npm` et comme runtime des programmes TypeScript.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Node.js**. .code 18 LTS télécharge la version LTS actuelle pour Windows x64 depuis nodejs.org (environ 34 Mo) et l'extrait dans le dossier indiqué ci-dessus. `npm` est inclus.

Une installation de Node.js dans le `PATH` est détectée et utilisée.

## Créer un projet

[Créer une application Node.js](code18:new/node-console). Le modèle contient :

```
package.json
index.js
.gitignore
```

`index.js` demande un nom avec `node:readline/promises` et écrit une réponse.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. Pour un dossier avec `package.json`, .code 18 LTS :

1. Exécute `npm install` et `npm run build` si `package.json` a un script `build`.
2. Vérifie la syntaxe de chaque fichier `.js`, `.mjs` et `.cjs` avec `node --check`.
3. Copie les fichiers du projet dans le conteneur. `node_modules` est ignoré ; les dossiers `dist`, `build` et `out` sont conservés.
4. Exécute `npm install --omit=dev` pour n'empaqueter que les dépendances de production.

Le programme démarre à partir du champ `main` de `package.json`, ou de `index.js`.

Les erreurs de syntaxe s'affichent dans la Liste d'erreurs. Une exception non gérée à l'exécution renvoie au fichier et à la ligne de la trace de pile.

> **Remarque** Un dossier qui contient `bunfig.toml` ou `bun.lock` est compilé comme projet [Bun](code18:topic/bun), et un dossier avec `deno.json` comme projet [Deno](code18:topic/deno).

## Exécuter sur d'autres ordinateurs

Le conteneur a besoin de **Node.js** sur l'ordinateur qui l'exécute. Le Redistributable propose de l'installer la première fois qu'il est nécessaire.

## Dépannage

**npm install échoue avec une erreur réseau.**
npm télécharge les packages depuis registry.npmjs.org. Vérifiez la connexion et les paramètres de proxy, puis recompilez.

**Cannot find module.**
Ajoutez le package à `dependencies` dans `package.json`, pas à `devDependencies`. Les dépendances de développement ne sont pas empaquetées.

## En savoir plus

* [Documentation de Node.js](https://nodejs.org/docs/latest/api/)
* [Apprendre Node.js](https://nodejs.org/learn)
* [Documentation de npm](https://docs.npmjs.com)
* [Référence JavaScript (MDN)](https://developer.mozilla.org/fr/docs/Web/JavaScript)
