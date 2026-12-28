# PHP

PHP est un langage de script surtout connu pour le développement web. Il exécute aussi des programmes en ligne de commande, et c'est ainsi que .code 18 LTS l'utilise.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **PHP**. .code 18 LTS télécharge la version x64 actuelle depuis windows.php.net (environ 32 Mo) et l'extrait dans le dossier indiqué ci-dessus.

Un `php.exe` présent dans le `PATH` est détecté et utilisé.

## Créer un projet

[Créer un script PHP](code18:new/php-script). Le modèle contient `index.php`, qui lit une ligne de l'entrée standard avec `fgets(STDIN)` et écrit une réponse.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. .code 18 LTS :

1. Vérifie la syntaxe de chaque fichier `.php` du projet avec `php -l`.
2. Copie les fichiers du projet dans le conteneur.

Le programme démarre à partir du fichier ouvert, ou de `index.php` ou `main.php`, et s'exécute avec `php <entry>`.

Les erreurs d'analyse s'affichent dans la Liste d'erreurs. Les avertissements et les exceptions non gérées à l'exécution renvoient au fichier et à la ligne indiqués par PHP.

### Extensions

La version Windows de PHP fournit des extensions comme `mbstring`, `openssl`, `curl` et `pdo_sqlite` sous forme de DLL dans le dossier `ext`. Pour en activer une, copiez `php.ini-development` en `php.ini` dans le dossier de PHP et retirez le `;` devant la ligne `extension=` :

```ini
extension_dir = "ext"
extension=mbstring
```

L'ordinateur qui exécute le programme a besoin de la même configuration `php.ini`.

## Exécuter sur d'autres ordinateurs

Le conteneur a besoin de **PHP** sur l'ordinateur qui l'exécute. Le Redistributable propose de l'installer la première fois qu'il est nécessaire.

## En savoir plus

* [Manuel PHP](https://www.php.net/manual/fr/)
* [PHP en ligne de commande](https://www.php.net/manual/fr/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)
