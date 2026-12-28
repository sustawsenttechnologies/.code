# Kotlin

Kotlin is a concise, statically typed language from JetBrains that runs on the Java Virtual Machine and works with Java code.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Kotlin**. .code 18 LTS downloads the Kotlin command-line compiler from the official GitHub releases (about 92 MB) and checks it against the published SHA-256 checksum. The compiler runs on Java, so [Java (Eclipse Temurin JDK)](code18:topic/java) is installed with it.

## Create a project

[Create a Kotlin console app](code18:new/kotlin-console). The template contains `Main.kt` with a `main` function that reads a line with `readlnOrNull()` and prints a reply.

## Build and run

Press <kbd>F5</kbd>. .code 18 LTS compiles every `.kt` file in the project folder into one jar that includes the Kotlin runtime:

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

Compiler errors appear in the Error List with file and line. An exception at run time is linked to the line in the stack trace.

The Kotlin compiler starts a Java virtual machine for each build, so a build takes a few seconds even for a small program.

> **Note** Gradle builds are not run. Use the Kotlin standard library and the Java class library.

## Run on other computers

The container needs a **Java Runtime** on the computer that runs it. The Redistributable offers to install Eclipse Temurin JRE the first time it is needed.

## Learn more

* [Kotlin documentation](https://kotlinlang.org/docs/home.html)
* [Kotlin tour](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [Command-line compiler](https://kotlinlang.org/docs/command-line.html)
* [Standard library](https://kotlinlang.org/api/core/kotlin-stdlib/)
