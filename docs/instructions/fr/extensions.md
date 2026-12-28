# Extensions

Les extensions ajoutent à l'éditeur de .code 18 LTS des outils, des langages, des thèmes de couleurs et des extraits de code. Ouvrez-les avec **Extensions > Gérer les extensions** ou <kbd>Ctrl</kbd>+<kbd>Maj</kbd>+<kbd>X</kbd>.

## Installer une extension

1. Ouvrez **Extensions > Gérer les extensions**.
2. Trouvez l'extension avec la recherche et les deux filtres (installées, mises à jour, catégorie).
3. Sélectionnez **Installer** et lisez ce que l'extension pourra faire.

Elle fonctionne aussitôt, sans redémarrer .code 18 LTS. Quand une version plus récente est publiée, le bouton devient **Mettre à jour**.

**Installer depuis un fichier** installe un fichier `.code18ext` reçu de quelqu'un d'autre. La liste des extensions ne le vérifie pas : installez-le seulement si vous faites confiance à son auteur.

## Ce qu'une extension peut faire

Chaque extension s'exécute dans une page isolée. Elle n'atteint ni vos fichiers, ni vos programmes, ni Internet sans votre accord lors de l'installation. Une mise à jour qui demande plus repose la question.

| Accès | Signification |
|---|---|
| Fichier ouvert | Lire et modifier le fichier dans l'éditeur. |
| Projet | Lire, ou aussi modifier, les fichiers du projet ouvert. Jamais ceux qui sont en dehors. |
| Internet | Envoyer et recevoir des données, pour toutes les adresses ou seulement celles indiquées. |
| Programmes | Exécuter les programmes qu'elle nomme, par exemple `git`. |

> [!WARNING]
> Une extension qui peut exécuter un programme peut faire tout ce que ce programme peut faire avec vos droits. Regardez qui l'a créée.

## Utiliser les extensions

Chaque extension a son entrée dans le menu **Extensions**, avec ses commandes et son volet. Les commandes peuvent aussi se trouver dans le menu contextuel du code et de l'explorateur de projet, et dans le lancement rapide (<kbd>Ctrl</kbd>+<kbd>Q</kbd>). Les thèmes de couleurs sont dans le menu **Affichage**, avec les thèmes de l'éditeur.

## Désactiver et supprimer

**Désactiver** garde l'extension sans l'exécuter. **Supprimer** l'efface avec tout ce qu'elle a enregistré. Si une extension est endommagée, lancez **Réparer** dans .code 18 LTS Setup.

## Extensions de .code 18 LTS

| Extension | Ce qu'elle ajoute |
|---|---|
| **Git** | Modifications, indexation, commits, branches, pull et push, historique et comparaison. Nécessite Git for Windows. <kbd>Ctrl</kbd>+<kbd>Maj</kbd>+<kbd>G</kbd> |
| **Client HTTP** | Envoie des requêtes à une API depuis un volet ou des fichiers `.http`. <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>R</kbd> envoie la requête au curseur. |
| **Aperçu Markdown** | Affiche un fichier `.md` tel qu'il apparaîtra, pendant la saisie. <kbd>Ctrl</kbd>+<kbd>Maj</kbd>+<kbd>V</kbd> |

## Extensions réservées à LTS

La fenêtre des extensions de .code 18 LTS contient aussi des extensions que le .code 18 normal ne propose pas. Le filtre **Réservée à LTS** les affiche. Les autres nouvelles extensions du .code 18 normal n'apparaissent pas dans LTS.

| Extension | Ce qu'elle ajoute |
|---|---|
| **Sécurité des dépendances** | Trouve les failles connues dans les paquets d'un projet (npm, NuGet, PyPI, Cargo, Go, Maven, Composer, RubyGems, Pub), indique la version qui les corrige et écrit un SBOM au format CycloneDX. |
| **Dates de support** | Montre jusqu'à quand les langages, environnements, frameworks et images de conteneur d'un projet reçoivent des correctifs de sécurité, et vers quelle version passer. |
| **Recherche de secrets** | Trouve les mots de passe, clés privées et jetons dans les fichiers d'un projet avant qu'ils n'atteignent un dépôt. Fonctionne sans internet et revérifie chaque fichier enregistré. |

## Créer la vôtre

Une extension est un dossier avec `extension.json` et du JavaScript. .code 18 Build Tools créent un exemple fonctionnel et le mettent en paquet :

```
dotcode extension new me.my-extension
dotcode extension pack my-extension
```

Installez le fichier `.code18ext` avec **Installer depuis un fichier**. Le format, l'API et l'ajout d'une extension à la liste sont décrits dans `extensions/README.md` du [dépôt de .code 18 LTS](https://github.com/sustawsenttechnologies/.code/tree/lts/extensions).
