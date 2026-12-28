# Dart SDK

Dart es un lenguaje de Google optimizado para clientes, que también usa Flutter. El Dart SDK compila programas de línea de comandos en ejecutables nativos autónomos.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Dart SDK**. .code 18 LTS descarga el último SDK estable para Windows x64 (unos 215 MB) y lo extrae en la carpeta indicada arriba.

Un `dart.exe` en el `PATH` se detecta y se usa.

## Crear un proyecto

[Crear una aplicación de consola de Dart](code18:new/dart-console). La plantilla contiene:

```
pubspec.yaml
bin\main.dart
.gitignore
```

Añada paquetes de pub.dev en `dependencies` de `pubspec.yaml`.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. .code 18 LTS:

1. Ejecuta `dart pub get` si la carpeta tiene `pubspec.yaml`.
2. Compila el archivo de entrada en un ejecutable nativo con `dart compile exe`.

El archivo de entrada es el que tiene abierto si contiene una función `main`, o `bin\<name>.dart`, `bin\main.dart` o `main.dart`, donde `<name>` es el `name` de `pubspec.yaml`.

Los errores del compilador aparecen en la Lista de errores. Una excepción no controlada en tiempo de ejecución se enlaza con la línea del seguimiento de pila.

## Ejecutar en otros equipos

El programa es un ejecutable nativo que incluye el runtime de Dart. El otro equipo solo necesita el Redistributable.

## Más información

* [Documentación de Dart](https://dart.dev/guides)
* [Recorrido por el lenguaje](https://dart.dev/language)
* [Aplicaciones de línea de comandos](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)
