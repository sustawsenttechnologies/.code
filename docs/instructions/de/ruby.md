# Ruby

Ruby ist eine dynamische Sprache, die auf einfachen, gut lesbaren Code ausgerichtet ist. .code 18 LTS installiert Ruby für Windows über RubyInstaller.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Ruby**. .code 18 LTS lädt den aktuellen RubyInstaller für Windows x64 ohne Devkit (etwa 20 MB) herunter und führt ihn unbeaufsichtigt für den aktuellen Benutzer aus, in den oben angezeigten Ordner.

Eine Ruby-Installation im `PATH` wird erkannt und verwendet.

## Projekt erstellen

[Ruby-Skript erstellen](code18:new/ruby-script). Die Vorlage enthält `main.rb`, das mit `gets` eine Zeile liest und eine Antwort ausgibt.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. .code 18 LTS:

1. Prüft jede `.rb`-Datei im Projekt mit `ruby -wc`, das Syntaxfehler und Warnungen meldet.
2. Kopiert die Projektdateien in den Container.

Das Programm beginnt bei der geöffneten Datei oder bei `main.rb` oder `app.rb`.

Syntaxfehler erscheinen in der **Fehlerliste**. Eine Ausnahme zur Laufzeit verweist auf Datei und Zeile im Backtrace.

### Gems

Gems werden nicht in den Container aufgenommen. Mit `gem install` installierte Gems werden zur Laufzeit aus der Ruby-Installation geladen, daher braucht der ausführende Computer dieselben Gems. Gems mit nativen Erweiterungen benötigen das MSYS2-Devkit, das .code 18 LTS nicht installiert.

## Auf anderen Computern ausführen

Der Container braucht **Ruby** auf dem ausführenden Computer. Die Redistributable bietet die Installation an, sobald es zum ersten Mal benötigt wird.

## Weitere Informationen

* [Ruby-Dokumentation](https://www.ruby-lang.org/de/documentation/)
* [Ruby in zwanzig Minuten](https://www.ruby-lang.org/de/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)
