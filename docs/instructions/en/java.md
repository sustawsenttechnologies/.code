# Java

Java is an object-oriented language that compiles to bytecode for the Java Virtual Machine. .code 18 LTS installs Eclipse Temurin, the OpenJDK build from the Eclipse Adoptium project.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Java (Eclipse Temurin JDK)**. .code 18 LTS downloads the JDK of the most recent long-term support release for Windows x64 from adoptium.net (about 200 MB) and extracts it into the folder above. It does not set `JAVA_HOME` for the rest of the system.

A JDK on the `PATH` or in `JAVA_HOME` is detected and used.

## Create a project

| Template | What you get |
|---|---|
| [Console App (Java)](code18:new/java-console) | `Main.java` that reads a line with `Scanner` and prints a reply |
| [Swing App (Java)](code18:new/java-swing) | `Main.java` with a `JFrame`, a text field and a button |

## Build and run

Press <kbd>F5</kbd>. .code 18 LTS:

1. Compiles every `.java` file in the project folder with `javac -encoding UTF-8`.
2. Finds the class with a `main` method. If several classes have one, the file you have open is used.
3. Creates `<Name>.jar` with that class as `Main-Class`. Files in `src\main\resources` are added to the jar.

Compiler errors appear in the Error List with file and line. An exception at run time is linked to the line in the stack trace.

The Debug configuration compiles with `-g`, which keeps local variable names and line numbers in stack traces.

Programs that use `javax.swing` or `java.awt` run as window applications.

> **Note** Maven and Gradle builds are not run. Libraries outside the JDK are not added to the class path, so use only the Java class library, or copy the source of a library into the project.

## Run on other computers

The container needs a **Java Runtime** on the computer that runs it. The Redistributable offers to install Eclipse Temurin JRE the first time it is needed.

## Learn more

* [Learn Java (dev.java)](https://dev.java/learn/)
* [Java SE API documentation](https://docs.oracle.com/en/java/javase/)
* [Swing tutorial](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)
