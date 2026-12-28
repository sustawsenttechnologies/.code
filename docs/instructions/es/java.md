# Java

Java es un lenguaje orientado a objetos que se compila en bytecode para la máquina virtual de Java. .code 18 LTS instala Eclipse Temurin, la compilación de OpenJDK del proyecto Eclipse Adoptium.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Java (Eclipse Temurin JDK)**. .code 18 LTS descarga el JDK de la versión con soporte a largo plazo más reciente para Windows x64 desde adoptium.net (unos 200 MB) y lo extrae en la carpeta indicada arriba. No establece `JAVA_HOME` para el resto del sistema.

Un JDK en el `PATH` o en `JAVA_HOME` se detecta y se usa.

## Crear un proyecto

| Plantilla | Qué obtiene |
|---|---|
| [Aplicación de consola (Java)](code18:new/java-console) | `Main.java`, que lee una línea con `Scanner` y escribe una respuesta |
| [Aplicación Swing (Java)](code18:new/java-swing) | `Main.java` con un `JFrame`, un campo de texto y un botón |

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. .code 18 LTS:

1. Compila todos los archivos `.java` de la carpeta del proyecto con `javac -encoding UTF-8`.
2. Busca la clase con un método `main`. Si varias clases lo tienen, se usa el archivo que tiene abierto.
3. Crea `<Name>.jar` con esa clase como `Main-Class`. Los archivos de `src\main\resources` se añaden al jar.

Los errores del compilador aparecen en la Lista de errores con archivo y línea. Una excepción en tiempo de ejecución se enlaza con la línea del seguimiento de pila.

La configuración Debug compila con `-g`, que conserva los nombres de variables locales y los números de línea en los seguimientos de pila.

Los programas que usan `javax.swing` o `java.awt` se ejecutan como aplicaciones de ventana.

> **Nota** No se ejecutan compilaciones de Maven ni Gradle. Las bibliotecas externas al JDK no se añaden a la ruta de clases, así que use solo la biblioteca de clases de Java o copie el código fuente de una biblioteca en el proyecto.

## Ejecutar en otros equipos

El contenedor necesita un **Java Runtime** en el equipo que lo ejecuta. El Redistributable ofrece instalar Eclipse Temurin JRE la primera vez que se necesita.

## Más información

* [Aprender Java (dev.java)](https://dev.java/learn/)
* [Documentación de la API de Java SE](https://docs.oracle.com/en/java/javase/)
* [Tutorial de Swing](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)
