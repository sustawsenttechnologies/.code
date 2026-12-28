# Java

Java est un langage orienté objet compilé en bytecode pour la machine virtuelle Java. .code 18 LTS installe Eclipse Temurin, la distribution OpenJDK du projet Eclipse Adoptium.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Java (Eclipse Temurin JDK)**. .code 18 LTS télécharge le JDK de la dernière version à support à long terme pour Windows x64 depuis adoptium.net (environ 200 Mo) et l'extrait dans le dossier indiqué ci-dessus. `JAVA_HOME` n'est pas défini pour le reste du système.

Un JDK présent dans le `PATH` ou dans `JAVA_HOME` est détecté et utilisé.

## Créer un projet

| Modèle | Contenu |
|---|---|
| [Application console (Java)](code18:new/java-console) | `Main.java`, qui lit une ligne avec `Scanner` et écrit une réponse |
| [Application Swing (Java)](code18:new/java-swing) | `Main.java` avec une `JFrame`, un champ de texte et un bouton |

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. .code 18 LTS :

1. Compile tous les fichiers `.java` du dossier du projet avec `javac -encoding UTF-8`.
2. Cherche la classe qui possède une méthode `main`. Si plusieurs classes en ont une, le fichier ouvert est utilisé.
3. Crée `<Name>.jar` avec cette classe comme `Main-Class`. Les fichiers de `src\main\resources` sont ajoutés au jar.

Les erreurs du compilateur s'affichent dans la Liste d'erreurs avec le fichier et la ligne. Une exception à l'exécution renvoie à la ligne de la trace de pile.

La configuration Debug compile avec `-g`, qui conserve les noms des variables locales et les numéros de ligne dans les traces de pile.

Les programmes qui utilisent `javax.swing` ou `java.awt` s'exécutent comme applications fenêtrées.

> **Remarque** Les compilations Maven et Gradle ne sont pas exécutées. Les bibliothèques extérieures au JDK ne sont pas ajoutées au classpath ; utilisez uniquement la bibliothèque de classes Java ou copiez le code source d'une bibliothèque dans le projet.

## Exécuter sur d'autres ordinateurs

Le conteneur a besoin d'un **Java Runtime** sur l'ordinateur qui l'exécute. Le Redistributable propose d'installer Eclipse Temurin JRE la première fois qu'il est nécessaire.

## En savoir plus

* [Apprendre Java (dev.java)](https://dev.java/learn/)
* [Documentation de l'API Java SE](https://docs.oracle.com/en/java/javase/)
* [Tutoriel Swing](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)
