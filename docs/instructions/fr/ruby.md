# Ruby

Ruby est un langage dynamique axé sur un code simple et lisible. .code 18 LTS installe Ruby pour Windows depuis RubyInstaller.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Ruby**. .code 18 LTS télécharge le RubyInstaller actuel pour Windows x64 sans le Devkit (environ 20 Mo) et l'exécute en mode silencieux pour l'utilisateur actuel, dans le dossier indiqué ci-dessus.

Une installation de Ruby dans le `PATH` est détectée et utilisée.

## Créer un projet

[Créer un script Ruby](code18:new/ruby-script). Le modèle contient `main.rb`, qui lit une ligne avec `gets` et écrit une réponse.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. .code 18 LTS :

1. Vérifie chaque fichier `.rb` du projet avec `ruby -wc`, qui signale les erreurs de syntaxe et les avertissements.
2. Copie les fichiers du projet dans le conteneur.

Le programme démarre à partir du fichier ouvert, ou de `main.rb` ou `app.rb`.

Les erreurs de syntaxe s'affichent dans la Liste d'erreurs. Une exception à l'exécution renvoie au fichier et à la ligne du backtrace.

### Gems

Les gems ne sont pas empaquetées dans le conteneur. Les gems installées avec `gem install` sont chargées depuis l'installation de Ruby à l'exécution ; l'ordinateur qui exécute le programme a donc besoin des mêmes gems. Les gems avec extensions natives nécessitent le Devkit MSYS2, que .code 18 LTS n'installe pas.

## Exécuter sur d'autres ordinateurs

Le conteneur a besoin de **Ruby** sur l'ordinateur qui l'exécute. Le Redistributable propose de l'installer la première fois qu'il est nécessaire.

## En savoir plus

* [Documentation de Ruby](https://www.ruby-lang.org/fr/documentation/)
* [Ruby en 20 minutes](https://www.ruby-lang.org/fr/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)
