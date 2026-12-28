# Go

Go to kompilowany język firmy Google o prostej składni, szybkiej kompilacji i bogatej bibliotece standardowej. Programy w Go kompilują się do jednego natywnego pliku wykonywalnego.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Go**. .code 18 LTS pobiera oficjalne archiwum dla Windows x64 z go.dev (około 80 MB) i rozpakowuje je do powyższego folderu. Zmienne `GOROOT` i `PATH` w systemie pozostają bez zmian.

Instalacja Go w `C:\Program Files\Go` lub dostępna w `PATH` jest wykrywana i używana.

## Tworzenie projektu

[Utwórz moduł Go](code18:new/go-console). Szablon zawiera:

```
go.mod
main.go
.gitignore
```

Nazwa modułu w `go.mod` staje się nazwą programu. Zależności dodaje się wierszem `import` i wierszem `require` w `go.mod` albo poleceniem `go get` uruchomionym w terminalu w folderze projektu.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. .code 18 LTS uruchamia:

```
go build -trimpath -ldflags="-s -w" -o <nazwa>.exe .
```

z ustawieniem `CGO_ENABLED=0` do `bin\Release` (pakowany do `<nazwa>.code18`, gdy wybrano taki wynik).

* `-trimpath` usuwa z programu nazwy lokalnych folderów.
* `-ldflags="-s -w"` pomija tablicę symboli w konfiguracji Release. Konfiguracja Debug ją zachowuje.
* Moduły wymienione w `go.mod` są pobierane przy pierwszej kompilacji.

Błędy kompilatora pojawiają się na liście błędów z plikiem, wierszem i kolumną. Panika w czasie działania wskazuje plik i wiersz wywołania, które się nie powiodło.

Pojedynczy plik `.go` bez `go.mod` jest kompilowany poleceniem `go build <plik>`.

## Uruchamianie na innych komputerach

Programy w Go są natywnymi plikami wykonywalnymi. Na drugim komputerze wystarczy Redistributable.

## Rozwiązywanie problemów

**go: cannot find main module.**
Otwórz folder zawierający `go.mod`, a nie folder nadrzędny.

**Pakiety korzystające z cgo nie kompilują się.**
cgo jest wyłączone, aby programy nie wymagały kompilatora C ani bibliotek DLL języka C. Użyj pakietu napisanego w całości w Go.

## Więcej informacji

* [A Tour of Go](https://go.dev/tour/)
* [Dokumentacja Go](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [Biblioteka standardowa](https://pkg.go.dev/std)
