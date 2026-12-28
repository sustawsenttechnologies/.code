# Kotlin

Kotlin es un lenguaje conciso y con tipos estáticos de JetBrains que se ejecuta en la máquina virtual de Java y funciona con código Java.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Kotlin**. .code 18 LTS descarga el compilador de línea de comandos de Kotlin desde las versiones oficiales de GitHub (unos 92 MB) y lo comprueba con la suma SHA-256 publicada. El compilador se ejecuta sobre Java, por lo que [Java (Eclipse Temurin JDK)](code18:topic/java) se instala con él.

## Crear un proyecto

[Crear una aplicación de consola de Kotlin](code18:new/kotlin-console). La plantilla contiene `Main.kt` con una función `main` que lee una línea con `readlnOrNull()` y escribe una respuesta.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. .code 18 LTS compila todos los archivos `.kt` de la carpeta del proyecto en un único jar que incluye el runtime de Kotlin:

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

Los errores del compilador aparecen en la Lista de errores con archivo y línea. Una excepción en tiempo de ejecución se enlaza con la línea del seguimiento de pila.

El compilador de Kotlin inicia una máquina virtual de Java en cada compilación, así que una compilación tarda unos segundos incluso para un programa pequeño.

> **Nota** No se ejecutan compilaciones de Gradle. Use la biblioteca estándar de Kotlin y la biblioteca de clases de Java.

## Ejecutar en otros equipos

El contenedor necesita un **Java Runtime** en el equipo que lo ejecuta. El Redistributable ofrece instalar Eclipse Temurin JRE la primera vez que se necesita.

## Más información

* [Documentación de Kotlin](https://kotlinlang.org/docs/home.html)
* [Recorrido por Kotlin](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [Compilador de línea de comandos](https://kotlinlang.org/docs/command-line.html)
* [Biblioteca estándar](https://kotlinlang.org/api/core/kotlin-stdlib/)
