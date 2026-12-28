# Electron

Electron permet de créer des applications de bureau avec HTML, CSS et JavaScript. Chaque application exécute un processus principal Node.js et une ou plusieurs fenêtres Chromium.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Electron**. .code 18 LTS télécharge la dernière version stable d'Electron pour Windows x64 depuis GitHub (environ 115 Mo). La compilation d'un projet nécessite aussi [Node.js](code18:topic/node) pour `npm` ; sélectionnez-le également.

Les projets ne téléchargent pas leur propre copie d'Electron. Pendant les compilations, .code 18 LTS définit `ELECTRON_SKIP_BINARY_DOWNLOAD=1`, et les programmes s'exécutent avec l'Electron installé ici.

## Créer un projet

[Créer une application Electron](code18:new/electron-app). Le modèle contient :

| Fichier | Rôle |
|---|---|
| `package.json` | Nom, version et `"main": "main.js"`. Indique `electron` dans `devDependencies`. |
| `main.js` | Processus principal. Crée la fenêtre et quitte à la fermeture de la dernière fenêtre. |
| `preload.js` | Transmet à la page les numéros de version d'Electron, Chromium et Node.js via `contextBridge`. |
| `index.html`, `styles.css`, `renderer.js` | La page affichée dans la fenêtre. |

La fenêtre conserve les valeurs par défaut d'Electron : l'isolation du contexte est activée et l'intégration Node.js désactivée, et `index.html` définit une Content Security Policy. Conservez ces réglages. La page ne doit accéder à Node.js que par les fonctions exposées par `preload.js`.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. Un dossier est compilé comme projet Electron lorsque `package.json` indique `electron` dans `dependencies` ou `devDependencies`. .code 18 LTS :

1. Exécute `npm run build` si `package.json` a un script `build`.
2. Vérifie la syntaxe de chaque fichier JavaScript avec `node --check`.
3. Copie le projet dans le conteneur, sans `node_modules`.
4. Installe les dépendances de production avec `npm install --omit=dev`.

L'application ouvre sa propre fenêtre. Les messages écrits avec `console.log` dans le processus principal s'affichent dans la fenêtre Sortie. Pour voir les messages de la page, ouvrez les outils de développement depuis le processus principal :

```js
window.webContents.openDevTools();
```

## Exécuter sur d'autres ordinateurs

Le conteneur a besoin d'**Electron** sur l'ordinateur qui l'exécute. Le Redistributable propose de l'installer la première fois qu'il est nécessaire, et tous les programmes Electron de cet ordinateur partagent la même copie. Chaque programme reste ainsi léger : le modèle est empaqueté dans un conteneur de quelques kilo-octets.

## Dépannage

**La fenêtre est vide.**
Vérifiez le chemin dans `window.loadFile(...)`. Les chemins sont relatifs au dossier qui contient `package.json`.

**require is not defined dans la page.**
C'est le comportement attendu avec l'isolation du contexte. Déplacez le code Node.js dans `main.js` ou `preload.js` et appelez-le via `contextBridge`.

## En savoir plus

* [Documentation d'Electron](https://www.electronjs.org/docs/latest/)
* [Modèle de processus](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [Liste de contrôle de sécurité](https://www.electronjs.org/docs/latest/tutorial/security)
* [API Electron](https://www.electronjs.org/docs/latest/api/app)
