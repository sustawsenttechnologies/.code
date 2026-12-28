# Go

Go è un linguaggio compilato di Google con una sintassi semplice, compilazioni rapide e un'ampia libreria standard. I programmi Go vengono compilati in un unico eseguibile nativo.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Go**. .code 18 LTS scarica l'archivio ufficiale per Windows x64 da go.dev (circa 80 MB) e lo estrae nella cartella indicata sopra. `GOROOT` e `PATH` non vengono modificati per il resto del sistema.

Un'installazione di Go in `C:\Program Files\Go` o nel `PATH` viene rilevata e usata.

## Creare un progetto

[Crea un modulo Go](code18:new/go-console). Il modello contiene:

```
go.mod
main.go
.gitignore
```

Il nome del modulo in `go.mod` diventa il nome del programma. Aggiungi le dipendenze con una riga `import` e una riga `require` in `go.mod`, oppure esegui `go get` in un terminale nella cartella del progetto.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. .code 18 LTS esegue:

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

con `CGO_ENABLED=0` in `bin\Release` (inserito in `<name>.code18` quando è selezionato questo formato).

* `-trimpath` rimuove dal programma i nomi delle cartelle locali.
* `-ldflags="-s -w"` esclude la tabella dei simboli nelle compilazioni Release. La configurazione Debug la mantiene.
* I moduli elencati in `go.mod` vengono scaricati alla prima compilazione.

Gli errori del compilatore compaiono nell'**Elenco errori** con file, riga e colonna. Un panic in fase di esecuzione mostra il file e la riga della chiamata non riuscita.

Un singolo file `.go` senza `go.mod` viene compilato con `go build <file>`.

## Esecuzione su altri computer

I programmi Go sono eseguibili nativi. Sull'altro computer basta il Redistributable.

## Risoluzione dei problemi

**go: cannot find main module.**
Apri la cartella che contiene `go.mod`, non una cartella superiore.

**I pacchetti che usano cgo non vengono compilati.**
cgo è disattivato, così i programmi non richiedono un compilatore C né DLL del runtime C. Usa un pacchetto scritto solo in Go.

## Altre informazioni

* [A Tour of Go](https://go.dev/tour/)
* [Documentazione di Go](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [Libreria standard](https://pkg.go.dev/std)
