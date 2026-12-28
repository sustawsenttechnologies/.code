# Dart SDK

Dart to język firmy Google zoptymalizowany pod kątem aplikacji klienckich, używany także przez Flutter. Dart SDK kompiluje programy wiersza poleceń do samodzielnych natywnych plików wykonywalnych.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Dart SDK**. .code 18 LTS pobiera najnowszy stabilny SDK dla Windows x64 (około 215 MB) i rozpakowuje go do powyższego folderu.

`dart.exe` dostępny w `PATH` jest wykrywany i używany.

## Tworzenie projektu

[Utwórz aplikację konsolową w Dart](code18:new/dart-console). Szablon zawiera:

```
pubspec.yaml
bin\main.dart
.gitignore
```

Pakiety z pub.dev dodaje się w sekcji `dependencies` pliku `pubspec.yaml`.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. .code 18 LTS:

1. Uruchamia `dart pub get`, gdy folder zawiera `pubspec.yaml`.
2. Kompiluje plik startowy do natywnego pliku wykonywalnego poleceniem `dart compile exe`.

Plikiem startowym jest otwarty plik, jeśli zawiera funkcję `main`, albo `bin\<nazwa>.dart`, `bin\main.dart` lub `main.dart`, gdzie `<nazwa>` to pole `name` w `pubspec.yaml`.

Błędy kompilatora pojawiają się na liście błędów. Nieobsłużony wyjątek w czasie działania prowadzi do wiersza ze stosu wywołań.

## Uruchamianie na innych komputerach

Program jest natywnym plikiem wykonywalnym z wbudowanym środowiskiem uruchomieniowym Dart. Na drugim komputerze wystarczy Redistributable.

## Więcej informacji

* [Dokumentacja Dart](https://dart.dev/guides)
* [Przewodnik po języku](https://dart.dev/language)
* [Aplikacje wiersza poleceń](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)
