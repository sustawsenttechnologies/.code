# Estensioni

Le estensioni aggiungono all'editor di .code 18 LTS strumenti, linguaggi, temi di colore e frammenti di codice. Aprile con **Estensioni > Gestisci estensioni** o <kbd>Ctrl</kbd>+<kbd>Maiusc</kbd>+<kbd>X</kbd>.

## Installare un'estensione

1. Apri **Estensioni > Gestisci estensioni**.
2. Trova l'estensione con la ricerca e i due filtri (installate, aggiornamenti, categoria).
3. Seleziona **Installa** e leggi che cosa potrà fare l'estensione.

Funziona subito, senza riavviare .code 18 LTS. Quando esce una versione più recente, il pulsante diventa **Aggiorna**.

**Installa da file** installa un file `.code18ext` ricevuto da qualcun altro. L'elenco delle estensioni non lo controlla: installalo solo se ti fidi dell'autore.

## Che cosa può fare un'estensione

Ogni estensione funziona in una pagina isolata. Non raggiunge file, programmi o Internet se non l'hai accettato durante l'installazione. Un aggiornamento che chiede di più lo domanda di nuovo.

| Accesso | Che cosa significa |
|---|---|
| File aperto | Leggere e modificare il file nell'editor. |
| Progetto | Leggere, o anche modificare, i file del progetto aperto. Mai quelli al di fuori. |
| Internet | Inviare e ricevere dati, per tutti gli indirizzi o solo per quelli indicati. |
| Programmi | Eseguire i programmi che indica, per esempio `git`. |

> [!WARNING]
> Un'estensione che può eseguire un programma può fare con i tuoi diritti tutto ciò che può fare quel programma. Guarda chi l'ha creata.

## Usare le estensioni

Ogni estensione ha una voce nel menu **Estensioni** con i suoi comandi e il suo pannello. I comandi possono trovarsi anche nel menu contestuale del codice e di Esplora progetto, e nell'avvio veloce (<kbd>Ctrl</kbd>+<kbd>Q</kbd>). I temi di colore sono nel menu **Visualizza**, con i temi dell'editor.

## Disattivare e rimuovere

**Disattiva** conserva l'estensione senza eseguirla. **Rimuovi** la elimina con tutto ciò che ha salvato. Se un'estensione è danneggiata, esegui **Ripara** in .code 18 LTS Setup.

## Estensioni di .code 18 LTS

| Estensione | Che cosa aggiunge |
|---|---|
| **Git** | Modifiche, preparazione, commit, rami, pull e push, cronologia e confronto. Richiede Git for Windows. <kbd>Ctrl</kbd>+<kbd>Maiusc</kbd>+<kbd>G</kbd> |
| **Client HTTP** | Invia richieste a un'API da un pannello o da file `.http`. <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>R</kbd> invia la richiesta al cursore. |
| **Anteprima Markdown** | Mostra un file `.md` come apparirà, mentre scrivi. <kbd>Ctrl</kbd>+<kbd>Maiusc</kbd>+<kbd>V</kbd> |

## Estensioni solo per LTS

La finestra delle estensioni di .code 18 LTS contiene anche estensioni che il normale .code 18 non offre. Il filtro **Solo per LTS** le mostra. Le altre nuove estensioni del normale .code 18 non compaiono in LTS.

| Estensione | Che cosa aggiunge |
|---|---|
| **Sicurezza delle dipendenze** | Trova le vulnerabilità note nei pacchetti di un progetto (npm, NuGet, PyPI, Cargo, Go, Maven, Composer, RubyGems, Pub), mostra la versione che le corregge e scrive un SBOM in CycloneDX. |
| **Date di supporto** | Mostra fino a quando linguaggi, runtime, framework e immagini di container di un progetto ricevono correzioni di sicurezza e a quale versione passare. |
| **Ricerca di segreti** | Trova password, chiavi private e token nei file di un progetto prima che arrivino in un repository. Funziona senza internet e ricontrolla ogni file salvato. |

## Creare la propria

Un'estensione è una cartella con `extension.json` e JavaScript. .code 18 Build Tools creano un esempio funzionante e lo impacchettano:

```
dotcode extension new me.my-extension
dotcode extension pack my-extension
```

Installa il file `.code18ext` con **Installa da file**. Il formato, l'API e come aggiungere un'estensione all'elenco sono descritti in `extensions/README.md` del [repository di .code 18 LTS](https://github.com/sustawsenttechnologies/.code/tree/lts/extensions).
