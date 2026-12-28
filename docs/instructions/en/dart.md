# Dart SDK

Dart is a client-optimized language from Google, also used by Flutter. The Dart SDK compiles command-line programs to self-contained native executables.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Dart SDK**. .code 18 LTS downloads the latest stable SDK for Windows x64 (about 215 MB) and extracts it into the folder above.

A `dart.exe` on the `PATH` is detected and used.

## Create a project

[Create a Dart console app](code18:new/dart-console). The template contains:

```
pubspec.yaml
bin\main.dart
.gitignore
```

Add packages from pub.dev under `dependencies` in `pubspec.yaml`.

## Build and run

Press <kbd>F5</kbd>. .code 18 LTS:

1. Runs `dart pub get` when the folder has `pubspec.yaml`.
2. Compiles the entry file to a native executable with `dart compile exe`.

The entry file is the file you have open if it has a `main` function, or `bin\<name>.dart`, `bin\main.dart` or `main.dart`, where `<name>` is the `name` in `pubspec.yaml`.

Compiler errors appear in the Error List. An unhandled exception at run time is linked to the line in the stack trace.

## Run on other computers

The program is a native executable that includes the Dart runtime. The other computer needs only the Redistributable.

## Learn more

* [Dart documentation](https://dart.dev/guides)
* [Language tour](https://dart.dev/language)
* [Command-line apps](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)
