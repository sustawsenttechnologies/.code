# Dart SDK

Dart, Google'ın istemci uygulamaları için iyileştirilmiş ve Flutter tarafından da kullanılan dilidir. Dart SDK, komut satırı programlarını bağımsız yerel yürütülebilir dosyalara derler.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Dart SDK** öğesini seçin. .code 18 LTS, Windows x64 için en son kararlı SDK'yı (yaklaşık 215 MB) indirir ve yukarıdaki klasöre çıkarır.

`PATH` üzerindeki bir `dart.exe` algılanır ve kullanılır.

## Proje oluşturma

[Bir Dart konsol uygulaması oluşturun](code18:new/dart-console). Şablon şunları içerir:

```
pubspec.yaml
bin\main.dart
.gitignore
```

pub.dev paketlerini `pubspec.yaml` içindeki `dependencies` altına ekleyin.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. .code 18 LTS:

1. Klasör `pubspec.yaml` içeriyorsa `dart pub get` çalıştırır.
2. Giriş dosyasını `dart compile exe` ile yerel bir yürütülebilir dosyaya derler.

Giriş dosyası, bir `main` işlevi içeriyorsa açık dosyadır; aksi halde `bin\<name>.dart`, `bin\main.dart` veya `main.dart` dosyasıdır. Burada `<name>`, `pubspec.yaml` içindeki `name` alanıdır.

Derleyici hataları **Hata Listesi**'nde görünür. İşlenmeyen bir çalışma zamanı özel durumu, yığın izlemesindeki satıra götürür.

## Başka bilgisayarlarda çalıştırma

Program, Dart çalışma zamanını içeren yerel bir yürütülebilir dosyadır. Diğer bilgisayarda yalnızca Redistributable gerekir.

## Daha fazla bilgi

* [Dart belgeleri](https://dart.dev/guides)
* [Dile genel bakış](https://dart.dev/language)
* [Komut satırı uygulamaları](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)
