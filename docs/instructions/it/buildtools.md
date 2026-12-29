# .code 18 Build Tools

.code 18 Build Tools compilano ed eseguono i progetti .code 18 senza l'editor. Contengono il compilatore `dotcode` e due righe di comando con tutti i linguaggi installati pronti. Build Tools si installano per tutti gli utenti in `C:\Program Files\.code 18 Build Tools`.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione e aggiornamenti

Seleziona **Installa** in cima a questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **.code 18 Build Tools**. Anche Setup li propone nella pagina **Linguaggi e strumenti**.

Quando viene pubblicata una build più recente, **Linguaggi e strumenti** la mostra accanto alla versione installata. Da una riga di comando:

```
dotcode buildtools status
dotcode buildtools update
```

Più versioni possono restare installate una accanto all'altra: `dotcode buildtools use <versione>` passa dall'una all'altra.

## Menu Start

La cartella **.code 18 Build Tools** del menu Start contiene due collegamenti:

| Collegamento | Cosa apre |
|---|---|
| **.code 18 Build Tools Command Prompt** | Il prompt dei comandi con tutti i linguaggi installati nel `PATH`. |
| **.code 18 Build Tools PowerShell** | PowerShell con tutti i linguaggi installati nel `PATH`. |

## Comandi più usati

| Comando | Cosa fa |
|---|---|
| `help` | Elenca tutti i comandi. `help <comando>` mostra le sue opzioni ed esempi. |
| `new <modello> <nome>` | Crea un progetto da un modello. |
| `build` | Compila il progetto nella cartella corrente. `build --code` lo impacchetta anche in un file `.code`. |
| `build --all` | Compila tutti i progetti nella cartella e nelle sottocartelle, più di uno alla volta. `--changed` tralascia quelli non modificati. |
| `run <programma>` | Esegue un programma `.code` o `.code18` in questa finestra. |
| `watch --run` | Compila ed esegue di nuovo il progetto a ogni modifica di un file. |
| `doctor` | Controlla Build Tools, ogni linguaggio, il `PATH` e le impostazioni di Windows, e indica cosa correggere. |
| `versions` | Mostra tutti i linguaggi installati con la loro versione. |
| `toolchains update` | Aggiorna i linguaggi installati da .code 18. `--check` mostra solo le novità. |
| `config export` | Salva i linguaggi installati in `.dotcodeconfig`. `config install` prepara un altro computer da quel file. |
| `binary <file>` | Mostra il contenuto di un EXE o di una DLL e quali DLL mancano. |

## Rimuovere Build Tools

Rimuovi **.code 18 Build Tools** in **App e funzionalità** nelle Impostazioni di Windows, oppure scrivi `dotcode buildtools uninstall`. I linguaggi installati da .code 18 restano.

Se nel menu Start manca un collegamento di Build Tools, esegui **Ripara** in .code 18 Setup.
