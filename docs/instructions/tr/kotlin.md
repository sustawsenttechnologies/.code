# Kotlin

Kotlin, JetBrains'in Java Sanal Makinesi üzerinde çalışan ve Java koduyla birlikte çalışan, kısa ve statik türlü bir dilidir.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Kotlin** öğesini seçin. .code 18 LTS, Kotlin komut satırı derleyicisini GitHub'daki resmi sürümlerden (yaklaşık 92 MB) indirir ve yayımlanan SHA-256 sağlama toplamıyla doğrular. Derleyici Java üzerinde çalıştığından [Java (Eclipse Temurin JDK)](code18:topic/java) de birlikte yüklenir.

## Proje oluşturma

[Bir Kotlin konsol uygulaması oluşturun](code18:new/kotlin-console). Şablon, `readlnOrNull()` ile bir satır okuyup yanıt yazdıran bir `main` işlevine sahip `Main.kt` dosyasını içerir.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. .code 18 LTS, proje klasöründeki her `.kt` dosyasını Kotlin çalışma zamanını içeren tek bir jar'a derler:

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

Derleyici hataları dosya ve satırla birlikte **Hata Listesi**'nde görünür. Çalışma zamanı özel durumu, yığın izlemesindeki satıra götürür.

Kotlin derleyicisi her derlemede bir Java Sanal Makinesi başlatır; bu nedenle küçük bir program için bile derleme birkaç saniye sürer.

> **Not** Gradle derlemeleri çalıştırılmaz. Kotlin standart kitaplığını ve Java sınıf kitaplığını kullanın.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı, onu çalıştıran bilgisayarda bir **Java Çalışma Zamanı** gerektirir. Redistributable, ilk ihtiyaç duyulduğunda Eclipse Temurin JRE'yi yüklemeyi önerir.

## Daha fazla bilgi

* [Kotlin belgeleri](https://kotlinlang.org/docs/home.html)
* [Kotlin turu](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [Komut satırı derleyicisi](https://kotlinlang.org/docs/command-line.html)
* [Standart kitaplık](https://kotlinlang.org/api/core/kotlin-stdlib/)
