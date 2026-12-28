# Ruby

Ruby, basit ve okunabilir koda odaklanan dinamik bir dildir. .code 18 LTS, Windows için Ruby'yi RubyInstaller'dan yükler.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Ruby** öğesini seçin. .code 18 LTS, Devkit içermeyen Windows x64 için geçerli RubyInstaller'ı (yaklaşık 20 MB) indirir ve geçerli kullanıcı için yukarıdaki klasöre sessizce çalıştırır.

`PATH` üzerindeki bir Ruby yüklemesi algılanır ve kullanılır.

## Proje oluşturma

[Bir Ruby betiği oluşturun](code18:new/ruby-script). Şablon, `gets` ile bir satır okuyup yanıt yazdıran `main.rb` dosyasını içerir.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. .code 18 LTS:

1. Projedeki her `.rb` dosyasını, sözdizimi hatalarını ve uyarıları bildiren `ruby -wc` ile denetler.
2. Proje dosyalarını kapsayıcıya kopyalar.

Program açık dosyadan ya da `main.rb` veya `app.rb` dosyasından başlar.

Sözdizimi hataları **Hata Listesi**'nde görünür. Çalışma zamanı özel durumu, backtrace'teki dosyaya ve satıra götürür.

### Gem'ler

Gem'ler kapsayıcıya eklenmez. `gem install` ile yüklenen gem'ler çalışma zamanında Ruby yüklemesinden yüklenir; bu nedenle programı çalıştıran bilgisayarda aynı gem'ler bulunmalıdır. Yerel uzantılı gem'ler, .code 18 LTS'in yüklemediği MSYS2 Devkit'i gerektirir.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı, onu çalıştıran bilgisayarda **Ruby** gerektirir. Redistributable, ilk ihtiyaç duyulduğunda yüklemeyi önerir.

## Daha fazla bilgi

* [Ruby belgeleri](https://www.ruby-lang.org/tr/documentation/)
* [Yirmi dakikada Ruby](https://www.ruby-lang.org/tr/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)
