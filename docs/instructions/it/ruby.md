# Ruby

Ruby è un linguaggio dinamico orientato a un codice semplice e leggibile. .code 18 LTS installa Ruby per Windows da RubyInstaller.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Ruby**. .code 18 LTS scarica il RubyInstaller corrente per Windows x64 senza Devkit (circa 20 MB) e lo esegue in modo silenzioso per l'utente corrente, nella cartella indicata sopra.

Un'installazione di Ruby nel `PATH` viene rilevata e usata.

## Creare un progetto

[Crea uno script Ruby](code18:new/ruby-script). Il modello contiene `main.rb`, che legge una riga con `gets` e stampa una risposta.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. .code 18 LTS:

1. Controlla ogni file `.rb` del progetto con `ruby -wc`, che segnala errori di sintassi e avvisi.
2. Copia i file del progetto nel contenitore.

Il programma parte dal file aperto, oppure da `main.rb` o `app.rb`.

Gli errori di sintassi compaiono nell'**Elenco errori**. Un'eccezione in fase di esecuzione rimanda al file e alla riga del backtrace.

### Gem

Le gem non vengono incluse nel contenitore. Le gem installate con `gem install` vengono caricate dall'installazione di Ruby in fase di esecuzione, quindi il computer che esegue il programma deve avere le stesse gem. Le gem con estensioni native richiedono il Devkit MSYS2, che .code 18 LTS non installa.

## Esecuzione su altri computer

Il contenitore richiede **Ruby** sul computer che lo esegue. Il Redistributable propone di installarlo la prima volta che serve.

## Altre informazioni

* [Documentazione di Ruby](https://www.ruby-lang.org/it/documentation/)
* [Ruby in venti minuti](https://www.ruby-lang.org/it/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)
