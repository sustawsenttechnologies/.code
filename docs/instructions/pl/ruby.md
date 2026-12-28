# Ruby

Ruby to dynamiczny język nastawiony na prosty i czytelny kod. .code 18 LTS instaluje Ruby dla Windows z RubyInstaller.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Ruby**. .code 18 LTS pobiera bieżący RubyInstaller dla Windows x64 bez Devkit (około 20 MB) i uruchamia go w trybie cichym dla bieżącego użytkownika, z instalacją do powyższego folderu.

Instalacja Ruby dostępna w `PATH` jest wykrywana i używana.

## Tworzenie projektu

[Utwórz skrypt Ruby](code18:new/ruby-script). Szablon zawiera `main.rb`, który wczytuje wiersz metodą `gets` i wypisuje odpowiedź.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. .code 18 LTS:

1. Sprawdza każdy plik `.rb` w projekcie poleceniem `ruby -wc`, które zgłasza błędy składni i ostrzeżenia.
2. Kopiuje pliki projektu do kontenera.

Program startuje z otwartego pliku albo z `main.rb` lub `app.rb`.

Błędy składni pojawiają się na liście błędów. Wyjątek w czasie działania prowadzi do pliku i wiersza ze śladu stosu.

### Gemy

Gemy nie są pakowane do kontenera. Gemy zainstalowane przez `gem install` są ładowane z instalacji Ruby w czasie działania, więc komputer, który uruchamia program, potrzebuje tych samych gemów. Gemy z rozszerzeniami natywnymi wymagają MSYS2 Devkit, którego .code 18 LTS nie instaluje.

## Uruchamianie na innych komputerach

Kontener wymaga **Ruby** na komputerze, który go uruchamia. Redistributable proponuje instalację, gdy jest potrzebna po raz pierwszy.

## Więcej informacji

* [Dokumentacja Ruby](https://www.ruby-lang.org/pl/documentation/)
* [Ruby w dwadzieścia minut](https://www.ruby-lang.org/pl/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)
