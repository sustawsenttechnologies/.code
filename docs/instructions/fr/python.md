# Python

Python est un langage polyvalent doté d'une vaste bibliothèque standard. .code 18 LTS possède son propre compilateur Python : il supprime les commentaires et le code inutilisé, et empaquette les modules du projet dans un conteneur qui démarre directement depuis l'archive.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Python**. .code 18 LTS télécharge le package CPython officiel pour Windows x64 depuis nuget.org (environ 22 Mo) et l'extrait dans le dossier indiqué ci-dessus. Python n'est pas enregistré dans Windows et le `PATH` n'est pas modifié.

Un Python 3.8 ou ultérieur existant est détecté et utilisé. .code 18 LTS le cherche dans cet ordre :

1. La variable d'environnement `CODE18_PYTHON`, avec le chemin complet de `python.exe`.
2. Le Python installé par .code 18 LTS.
3. Les installations enregistrées dans Windows (PEP 514), y compris celles de python.org.
4. Le lanceur `py` et le `PATH`.

## Créer un projet

[Créer une application Python](code18:new/python-console). Le modèle contient `main.py`, qui demande un nom et écrit une réponse.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. Le programme démarre à partir du fichier ouvert, ou de `__main__.py`, `main.py` ou `app.py`. Le conteneur porte le nom du dossier du projet.

Le compilateur :

1. Suit les imports à partir du fichier d'entrée et empaquette tous les modules et packages qui font partie du dossier du projet.
2. Supprime les commentaires, les docstrings et les lignes vides, et raccourcit l'indentation.
3. Omet les fonctions et les classes qui ne sont jamais utilisées.

Les erreurs de syntaxe s'affichent dans la Liste d'erreurs avant toute exécution. Une exception à l'exécution renvoie à la ligne du traceback.

La configuration Debug conserve les numéros de ligne, pour que les tracebacks correspondent exactement à votre code source.

### Contrôler ce que le compilateur supprime

Le code atteint uniquement via `getattr`, `globals()`, `eval` ou des mécanismes similaires est détecté, et le module qui l'utilise est empaqueté entièrement. Utilisez ces commentaires si vous avez besoin de plus de contrôle :

| Commentaire | Effet |
|---|---|
| `# c18: keep` | Sur la ligne qui définit une fonction ou une classe, ou la ligne précédente : la conserve même si rien ne l'appelle. |
| `# c18: no-shake` | N'importe où dans un module : conserve tout le contenu de ce module. |
| `# c18: no-split` | Sur la ligne qui définit une fonction, ou la ligne précédente : dans un conteneur `.code18`, garde la fonction dans son module au lieu de la charger au premier appel. |

### Packages pip

Seuls les modules du dossier du projet sont empaquetés. Les packages installés avec `pip`, comme `requests` ou `numpy`, sont importés depuis l'installation de Python à l'exécution. L'ordinateur qui exécute le programme a besoin des mêmes packages.

## Exécuter sur d'autres ordinateurs

Le conteneur a besoin de **Python 3.8 ou ultérieur** sur l'ordinateur qui l'exécute. Le Redistributable propose d'installer Python la première fois qu'il est nécessaire.

## Dépannage

**ModuleNotFoundError pour un package installé avec pip.**
Le package est installé pour un autre Python que celui utilisé par .code 18 LTS. Vérifiez la version en haut de cette page et exécutez `"{{exe}}" -m pip install <package>`.

**Une fonction manque à l'exécution.**
Le compilateur l'a supprimée parce qu'il n'a trouvé aucune référence à celle-ci. Ajoutez `# c18: keep` à la ligne qui la définit.

## En savoir plus

* [Tutoriel Python](https://docs.python.org/fr/3/tutorial/)
* [Bibliothèque standard Python](https://docs.python.org/fr/3/library/)
* [Référence du langage Python](https://docs.python.org/fr/3/reference/)
* [Python Package Index](https://pypi.org)
