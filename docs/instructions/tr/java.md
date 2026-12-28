# Java

Java, Java Sanal Makinesi için bayt koduna derlenen nesne yönelimli bir dildir. .code 18 LTS, Eclipse Adoptium projesinin OpenJDK derlemesi olan Eclipse Temurin'i yükler.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Java (Eclipse Temurin JDK)** öğesini seçin. .code 18 LTS, Windows x64 için en son uzun süreli destek sürümünün JDK'sını adoptium.net'ten (yaklaşık 200 MB) indirir ve yukarıdaki klasöre çıkarır. Sistemin geri kalanı için `JAVA_HOME` ayarlanmaz.

`PATH` üzerindeki veya `JAVA_HOME` içindeki bir JDK algılanır ve kullanılır.

## Proje oluşturma

| Şablon | İçerik |
|---|---|
| [Konsol Uygulaması (Java)](code18:new/java-console) | `Scanner` ile bir satır okuyup yanıt yazdıran `Main.java` |
| [Swing Uygulaması (Java)](code18:new/java-swing) | Bir `JFrame`, metin alanı ve düğme içeren `Main.java` |

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. .code 18 LTS:

1. Proje klasöründeki her `.java` dosyasını `javac -encoding UTF-8` ile derler.
2. `main` yöntemi olan sınıfı bulur. Birden fazla sınıfta varsa açık dosya kullanılır.
3. Bu sınıfı `Main-Class` olarak kullanan `<Ad>.jar` oluşturur. `src\main\resources` içindeki dosyalar jar'a eklenir.

Derleyici hataları dosya ve satırla birlikte **Hata Listesi**'nde görünür. Çalışma zamanı özel durumu, yığın izlemesindeki satıra götürür.

Debug yapılandırması `-g` ile derler; bu da yığın izlemelerinde yerel değişken adlarını ve satır numaralarını korur.

`javax.swing` veya `java.awt` kullanan programlar pencereli uygulama olarak çalışır.

> **Not** Maven ve Gradle derlemeleri çalıştırılmaz. JDK dışındaki kitaplıklar sınıf yoluna eklenmez: yalnızca Java sınıf kitaplığını kullanın veya bir kitaplığın kaynak kodunu projeye kopyalayın.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı, onu çalıştıran bilgisayarda bir **Java Çalışma Zamanı** gerektirir. Redistributable, ilk ihtiyaç duyulduğunda Eclipse Temurin JRE'yi yüklemeyi önerir.

## Daha fazla bilgi

* [Java öğrenin (dev.java)](https://dev.java/learn/)
* [Java SE API belgeleri](https://docs.oracle.com/en/java/javase/)
* [Swing öğreticisi](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)
