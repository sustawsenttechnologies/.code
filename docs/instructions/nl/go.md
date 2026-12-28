# Go

Go is een gecompileerde taal van Google met een eenvoudige syntaxis, snelle builds en een uitgebreide standaardbibliotheek. Go-programma's worden gecompileerd tot één systeemeigen uitvoerbaar bestand.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Go**. .code 18 LTS downloadt het officiële Windows x64-archief van go.dev (ongeveer 80 MB) en pakt het uit in de map hierboven. `GOROOT` en `PATH` worden voor de rest van het systeem niet gewijzigd.

Een Go-installatie in `C:\Program Files\Go` of in `PATH` wordt gedetecteerd en gebruikt.

## Een project maken

[Maak een Go-module](code18:new/go-console). Het sjabloon bevat:

```
go.mod
main.go
.gitignore
```

De modulenaam in `go.mod` wordt de programmanaam. Voeg afhankelijkheden toe met een `import`-regel en een `require`-regel in `go.mod`, of voer `go get` uit in een terminal in de projectmap.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. .code 18 LTS voert uit:

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

met `CGO_ENABLED=0` naar `bin\Release` (verpakt in `<name>.code18` wanneer die uitvoerindeling is geselecteerd).

* `-trimpath` verwijdert lokale mapnamen uit het programma.
* `-ldflags="-s -w"` laat de symbooltabel weg in Release-builds. De configuratie Debug behoudt die.
* Modules in `go.mod` worden bij de eerste build gedownload.

Compilerfouten verschijnen in de **Foutenlijst** met bestand, regel en kolom. Een panic tijdens uitvoering toont het bestand en de regel van de mislukte aanroep.

Eén `.go`-bestand zonder `go.mod` wordt gebouwd met `go build <file>`.

## Uitvoeren op andere computers

Go-programma's zijn systeemeigen uitvoerbare bestanden. De andere computer heeft alleen Redistributable nodig.

## Problemen oplossen

**go: cannot find main module.**
Open de map die `go.mod` bevat, niet een bovenliggende map.

**Pakketten die cgo gebruiken, worden niet gebouwd.**
cgo is uitgeschakeld, zodat programma's geen C-compiler of C-runtime-DLL's nodig hebben. Gebruik een pakket dat volledig in Go is geschreven.

## Meer informatie

* [A Tour of Go](https://go.dev/tour/)
* [Go-documentatie](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [Standaardbibliotheek](https://pkg.go.dev/std)
