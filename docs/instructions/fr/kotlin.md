# Kotlin

Kotlin est un langage concis à typage statique de JetBrains qui s'exécute sur la machine virtuelle Java et fonctionne avec le code Java.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Kotlin**. .code 18 LTS télécharge le compilateur en ligne de commande Kotlin depuis les versions officielles sur GitHub (environ 92 Mo) et le vérifie avec la somme SHA-256 publiée. Le compilateur s'exécute sur Java ; [Java (Eclipse Temurin JDK)](code18:topic/java) est donc installé avec lui.

## Créer un projet

[Créer une application console Kotlin](code18:new/kotlin-console). Le modèle contient `Main.kt` avec une fonction `main` qui lit une ligne avec `readlnOrNull()` et écrit une réponse.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. .code 18 LTS compile tous les fichiers `.kt` du dossier du projet en un seul jar qui inclut le runtime Kotlin :

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

Les erreurs du compilateur s'affichent dans la Liste d'erreurs avec le fichier et la ligne. Une exception à l'exécution renvoie à la ligne de la trace de pile.

Le compilateur Kotlin démarre une machine virtuelle Java à chaque compilation ; une compilation prend donc quelques secondes, même pour un petit programme.

> **Remarque** Les compilations Gradle ne sont pas exécutées. Utilisez la bibliothèque standard Kotlin et la bibliothèque de classes Java.

## Exécuter sur d'autres ordinateurs

Le conteneur a besoin d'un **Java Runtime** sur l'ordinateur qui l'exécute. Le Redistributable propose d'installer Eclipse Temurin JRE la première fois qu'il est nécessaire.

## En savoir plus

* [Documentation de Kotlin](https://kotlinlang.org/docs/home.html)
* [Visite guidée de Kotlin](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [Compilateur en ligne de commande](https://kotlinlang.org/docs/command-line.html)
* [Bibliothèque standard](https://kotlinlang.org/api/core/kotlin-stdlib/)
