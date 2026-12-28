# Python

Python è un linguaggio di uso generale con un'ampia libreria standard. .code 18 LTS ha un proprio compilatore Python: rimuove i commenti e il codice inutilizzato e inserisce i moduli del progetto in un contenitore che si avvia direttamente dal file.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Python**. .code 18 LTS scarica da nuget.org il pacchetto CPython ufficiale per Windows x64 (circa 22 MB) e lo estrae nella cartella indicata sopra. Python non viene registrato in Windows e il `PATH` non viene modificato.

Un Python 3.8 o successivo già presente viene rilevato e usato. .code 18 LTS lo cerca in questo ordine:

1. La variabile di ambiente `CODE18_PYTHON`, impostata sul percorso completo di `python.exe`.
2. Il Python installato da .code 18 LTS.
3. Le installazioni registrate in Windows (PEP 514), comprese quelle di python.org.
4. Il launcher `py` e il `PATH`.

## Creare un progetto

[Crea un'app Python](code18:new/python-console). Il modello contiene `main.py`, che chiede un nome e stampa una risposta.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. Il programma parte dal file aperto, oppure da `__main__.py`, `main.py` o `app.py`. Il contenitore prende il nome della cartella del progetto.

Il compilatore:

1. Segue le importazioni a partire dal file di avvio e inserisce ogni modulo e pacchetto che fa parte della cartella del progetto.
2. Rimuove commenti, docstring e righe vuote e accorcia il rientro.
3. Esclude le funzioni e le classi che non vengono mai usate.

Gli errori di sintassi compaiono nell'**Elenco errori** prima che venga eseguito qualcosa. Un'eccezione in fase di esecuzione rimanda alla riga del traceback.

La configurazione Debug mantiene invariati i numeri di riga, così i traceback corrispondono esattamente al codice sorgente.

### Controllare ciò che il compilatore rimuove

Il codice raggiunto solo tramite `getattr`, `globals()`, `eval` o simili viene rilevato, e il modulo che lo usa viene incluso per intero. Usa questi commenti quando ti serve più controllo:

| Commento | Effetto |
|---|---|
| `# c18: keep` | Sulla riga che definisce una funzione o una classe, o su quella precedente: la mantiene anche se nulla la chiama. |
| `# c18: no-shake` | In qualsiasi punto di un modulo: mantiene tutto il contenuto del modulo. |
| `# c18: no-split` | Sulla riga che definisce una funzione, o su quella precedente: in un contenitore `.code18`, mantiene la funzione nel suo modulo invece di caricarla alla prima chiamata. |

### Pacchetti da pip

Vengono inclusi solo i moduli all'interno della cartella del progetto. I pacchetti installati con `pip`, come `requests` o `numpy`, vengono importati dall'installazione di Python in fase di esecuzione. Il computer che esegue il programma deve avere gli stessi pacchetti.

## Esecuzione su altri computer

Il contenitore richiede **Python 3.8 o successivo** sul computer che lo esegue. Il Redistributable propone di installare Python la prima volta che serve.

## Risoluzione dei problemi

**ModuleNotFoundError per un pacchetto installato con pip.**
Il pacchetto è installato per un Python diverso da quello usato da .code 18 LTS. Controlla la versione in alto in questa pagina, poi esegui `"{{exe}}" -m pip install <package>`.

**Una funzione manca in fase di esecuzione.**
Il compilatore l'ha rimossa perché non ha trovato riferimenti. Aggiungi `# c18: keep` alla riga che la definisce.

## Altre informazioni

* [Tutorial di Python](https://docs.python.org/3/tutorial/)
* [Libreria standard di Python](https://docs.python.org/3/library/)
* [Riferimento del linguaggio Python](https://docs.python.org/3/reference/)
* [Python Package Index](https://pypi.org)
