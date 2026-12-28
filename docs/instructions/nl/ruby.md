# Ruby

Ruby is een dynamische taal die draait om eenvoudige, leesbare code. .code 18 LTS installeert Ruby voor Windows via RubyInstaller.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Ruby**. .code 18 LTS downloadt de huidige RubyInstaller voor Windows x64 zonder Devkit (ongeveer 20 MB) en voert die op de achtergrond uit voor de huidige gebruiker, in de map hierboven.

Een Ruby-installatie in `PATH` wordt gedetecteerd en gebruikt.

## Een project maken

[Maak een Ruby-script](code18:new/ruby-script). Het sjabloon bevat `main.rb`, dat met `gets` een regel leest en een antwoord afdrukt.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. .code 18 LTS:

1. Controleert elk `.rb`-bestand in het project met `ruby -wc`, dat syntaxisfouten en waarschuwingen meldt.
2. Kopieert de projectbestanden naar de container.

Het programma begint bij het geopende bestand, of bij `main.rb` of `app.rb`.

Syntaxisfouten verschijnen in de **Foutenlijst**. Een uitzondering tijdens uitvoering verwijst naar het bestand en de regel in de backtrace.

### Gems

Gems worden niet in de container opgenomen. Gems die met `gem install` zijn geïnstalleerd, worden tijdens uitvoering uit de Ruby-installatie geladen, dus de computer die het programma uitvoert, moet dezelfde gems hebben. Gems met systeemeigen extensies hebben de MSYS2 Devkit nodig, die .code 18 LTS niet installeert.

## Uitvoeren op andere computers

De container heeft **Ruby** nodig op de computer die hem uitvoert. Redistributable biedt aan om het te installeren wanneer het voor het eerst nodig is.

## Meer informatie

* [Ruby-documentatie](https://www.ruby-lang.org/nl/documentation/)
* [Ruby in twintig minuten](https://www.ruby-lang.org/nl/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)
