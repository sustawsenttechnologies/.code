# .code 18 Build Tools

.code 18 Build Tools compilent et exécutent les projets .code 18 sans l'éditeur. Ils contiennent le compilateur `dotcode` et deux invites de commandes où tous les langages installés sont prêts. Build Tools s'installent pour tous les utilisateurs dans `C:\Program Files\.code 18 Build Tools`.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installation et mises à jour

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** et cochez **.code 18 Build Tools**. Setup les propose aussi sur sa page **Langages et outils**.

Quand une compilation plus récente est publiée, **Langages et outils** l'affiche à côté de la version installée. Depuis une invite de commandes :

```
dotcode buildtools status
dotcode buildtools update
```

Plusieurs versions peuvent rester installées côte à côte : `dotcode buildtools use <version>` passe de l'une à l'autre.

## Menu Démarrer

Le dossier **.code 18 Build Tools** du menu Démarrer contient deux raccourcis :

| Raccourci | Ce qu'il ouvre |
|---|---|
| **.code 18 Build Tools Command Prompt** | L'invite de commandes avec tous les langages installés dans le `PATH`. |
| **.code 18 Build Tools PowerShell** | PowerShell avec tous les langages installés dans le `PATH`. |

## Commandes les plus utilisées

| Commande | Effet |
|---|---|
| `help` | Liste toutes les commandes. `help <commande>` affiche ses options et des exemples. |
| `new <modèle> <nom>` | Crée un projet à partir d'un modèle. |
| `build` | Compile le projet du dossier actuel. `build --code` l'empaquette aussi dans un fichier `.code`. |
| `build --all` | Compile tous les projets du dossier et de ses sous-dossiers, plusieurs à la fois. `--changed` ignore ceux qui n'ont pas changé. |
| `run <programme>` | Exécute un programme `.code` ou `.code18` dans cette fenêtre. |
| `watch --run` | Compile et exécute de nouveau le projet à chaque modification d'un fichier. |
| `doctor` | Vérifie Build Tools, chaque langage, le `PATH` et les paramètres de Windows, et indique quoi corriger. |
| `versions` | Affiche tous les langages installés avec leur version. |
| `toolchains update` | Met à jour les langages installés par .code 18. `--check` indique seulement les nouveautés. |
| `config export` | Enregistre les langages installés dans `.dotcodeconfig`. `config install` prépare un autre ordinateur à partir de ce fichier. |
| `binary <file>` | Montre le contenu d'un EXE ou d'une DLL et les DLL manquantes. |

## Supprimer Build Tools

Supprimez **.code 18 Build Tools** dans **Applications et fonctionnalités** des Paramètres de Windows, ou tapez `dotcode buildtools uninstall`. Les langages installés par .code 18 restent.

S'il manque dans le menu Démarrer un raccourci de Build Tools, lancez **Réparer** dans .code 18 Setup.
