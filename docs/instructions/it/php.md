# PHP

PHP è un linguaggio di scripting noto soprattutto per lo sviluppo web. Esegue anche programmi da riga di comando, ed è così che lo usa .code 18 LTS.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **PHP**. .code 18 LTS scarica da windows.php.net la build x64 corrente (circa 32 MB) e la estrae nella cartella indicata sopra.

Un `php.exe` nel `PATH` viene rilevato e usato.

## Creare un progetto

[Crea uno script PHP](code18:new/php-script). Il modello contiene `index.php`, che legge una riga dallo standard input con `fgets(STDIN)` e stampa una risposta.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. .code 18 LTS:

1. Controlla la sintassi di ogni file `.php` del progetto con `php -l`.
2. Copia i file del progetto nel contenitore.

Il programma parte dal file aperto, oppure da `index.php` o `main.php`, e viene eseguito con `php <entry>`.

Gli errori di analisi compaiono nell'**Elenco errori**. Gli avvisi e le eccezioni non gestite in fase di esecuzione rimandano al file e alla riga indicati da PHP.

### Estensioni

La build di PHP per Windows include estensioni come `mbstring`, `openssl`, `curl` e `pdo_sqlite` come DLL nella cartella `ext`. Per attivarne una, copia `php.ini-development` in `php.ini` nella cartella di PHP e rimuovi il `;` davanti alla riga `extension=`:

```ini
extension_dir = "ext"
extension=mbstring
```

Il computer che esegue il programma deve avere le stesse impostazioni di `php.ini`.

## Esecuzione su altri computer

Il contenitore richiede **PHP** sul computer che lo esegue. Il Redistributable propone di installarlo la prima volta che serve.

## Altre informazioni

* [Manuale di PHP](https://www.php.net/manual/it/)
* [PHP da riga di comando](https://www.php.net/manual/it/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)
