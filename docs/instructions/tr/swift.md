# Swift

Swift, Apple'ın swift.org'da açık kaynak olarak geliştirilen genel amaçlı dilidir. Windows araç zinciri derleyiciyi, Swift Package Manager'ı ve Foundation'ı içerir ve programları yerel yürütülebilir dosyalara derler.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Swift** öğesini seçin. .code 18 LTS en son sürümü swift.org'dan (yaklaşık 2 GB) indirir ve yükleyicisini kullanıcı hesabınız için `%LocalAppData%\Programs\Swift` konumuna çalıştırır. Yüklendikten sonra Swift yaklaşık 5 GB yer kaplar.

Swift, programları Microsoft bağlayıcısıyla bağlar; bu nedenle **MSVC Build Tools** ve Windows SDK gerekir. Bunlar eksikse .code 18 LTS önce onları yükler.

Önceden yüklenmiş bir Swift (swift.org, winget veya Swift yükleyicisinden) algılanır ve kullanılır.

## Proje oluşturma

İki şablon vardır:

* [Konsol Uygulaması](code18:new/swift-console): `swiftc` ile derlenen tek bir `main.swift`.
* [Swift Paketi](code18:new/swift-package): Swift Package Manager ile derlenen bir paket:

```
Package.swift
Sources\<Ad>\main.swift
.gitignore
```

Paketleri `Package.swift` içindeki `dependencies` altına ekleyin. Swift Package Manager bunları sonraki derlemede indirir.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. .code 18 LTS:

1. Klasörde `Package.swift` varsa `swift build` çalıştırır ve orada belirtilen yürütülebilir ürünü kullanır.
2. Aksi halde klasördeki tüm `.swift` dosyalarını `swiftc` ile tek bir programa derler. Program `main.swift` dosyasında veya `@main` ile işaretlenmiş türde başlar.
3. Programın kullandığı Swift çalışma zamanı kitaplıklarını (`swiftCore.dll`, `Foundation.dll` ve diğerleri) kapsayıcıya ekler.

Release derlemeleri iyileştirilir (`-O`). Debug derlemeleri hata ayıklama bilgilerini korur; böylece bir çökme dosyayı ve satırı belirtir.

Derleyici hataları **Hata Listesi**'nde görünür. Aralık dışı dizin gibi çalışma zamanı önemli hataları, buna neden olan satıra götürür.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı Swift çalışma zamanını içerir, bu nedenle diğer bilgisayarda yalnızca Redistributable gerekir. Foundation'ı içe aktaran programlar daha büyüktür, çünkü Foundation kendi Unicode verilerini getirir.

## Daha fazla bilgi

* [Swift belgeleri](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)
