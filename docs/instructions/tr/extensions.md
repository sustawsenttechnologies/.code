# Uzantılar

Uzantılar .code 18 LTS düzenleyicisine araçlar, diller, renk temaları ve kod parçacıkları ekler. **Uzantılar > Uzantıları yönet** ile ya da <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>X</kbd> ile açın.

## Uzantı yükleme

1. **Uzantılar > Uzantıları yönet** öğesini açın.
2. Uzantıyı arama kutusu ve iki filtreyle bulun (yüklü, güncellemeler, kategori).
3. **Yükle** öğesini seçin ve uzantının neler yapabileceğini okuyun.

Hemen çalışır, .code 18 LTS yeniden başlatılmaz. Daha yeni bir sürüm yayımlandığında düğme **Güncelle** olur.

**Dosyadan yükle**, başka birinden aldığınız bir `.code18ext` dosyasını yükler. Uzantı listesi bu dosyayı denetlemez; yalnızca yazarına güveniyorsanız yükleyin.

## Uzantı neler yapabilir

Her uzantı yalıtılmış bir sayfada çalışır. Yükleme sırasında izin vermediyseniz dosyalarınıza, programlarınıza ya da internete ulaşamaz. Daha fazlasını isteyen bir güncelleme yeniden sorar.

| Erişim | Anlamı |
|---|---|
| Açık dosya | Düzenleyicideki dosyayı okumak ve değiştirmek. |
| Proje | Açık projenin dosyalarını okumak, bazen de değiştirmek. Dışındaki dosyaları asla. |
| İnternet | Tüm adreslerle ya da yalnızca belirtilenlerle veri alışverişi. |
| Programlar | Adı geçen programları çalıştırmak, örneğin `git`. |

> [!WARNING]
> Bir programı çalıştırabilen uzantı, sizin haklarınızla o programın yapabildiği her şeyi yapabilir. Kimin yaptığına bakın.

## Uzantıları kullanma

Her uzantının **Uzantılar** menüsünde komutları ve paneliyle kendi öğesi vardır. Komutlar kodun ve proje gezgininin sağ tık menüsünde ve hızlı başlatmada (<kbd>Ctrl</kbd>+<kbd>Q</kbd>) da olabilir. Renk temaları **Görünüm** menüsünde, düzenleyici temalarının yanındadır.

## Kapatma ve kaldırma

**Kapat** uzantıyı çalıştırmadan tutar. **Kaldır** onu kaydettiği her şeyle siler. Bir uzantı hasarlıysa .code 18 LTS Setup'ta **Onar**'ı çalıştırın.

## .code 18 LTS uzantıları

| Uzantı | Ne ekler |
|---|---|
| **Git** | Değişiklikler, hazırlama, commit'ler, dallar, pull ve push, geçmiş ve karşılaştırma. Git for Windows gerekir. <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>G</kbd> |
| **HTTP İstemcisi** | Bir API'ye panelden ya da `.http` dosyalarından istek gönderir. <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>R</kbd> imleçteki isteği gönderir. |
| **Markdown Önizleme** | Bir `.md` dosyasını siz yazarken görüneceği gibi gösterir. <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>V</kbd> |

## Yalnızca LTS için uzantılar

.code 18 LTS uzantı penceresinde, normal .code 18'in sunmadığı uzantılar da bulunur. **Yalnızca LTS için** filtresi bunları gösterir. Normal .code 18'in diğer yeni uzantıları LTS'de görünmez.

| Uzantı | Ne ekler |
|---|---|
| **Bağımlılık Güvenliği** | Bir projenin paketlerindeki bilinen açıkları bulur (npm, NuGet, PyPI, Cargo, Go, Maven, Composer, RubyGems, Pub), düzelten sürümü gösterir ve CycloneDX biçiminde SBOM yazar. |
| **Destek Tarihleri** | Bir projenin dillerinin, çalışma ortamlarının, çatılarının ve kapsayıcı görüntülerinin güvenlik düzeltmelerini ne zamana kadar alacağını ve hangi sürüme geçileceğini gösterir. |
| **Gizli Bilgi Taraması** | Bir projenin dosyalarındaki parolaları, özel anahtarları ve erişim belirteçlerini depoya ulaşmadan bulur. İnternetsiz çalışır ve kaydettiğiniz her dosyaya yeniden bakar. |

## Kendi uzantınız

Uzantı, `extension.json` ve JavaScript içeren bir klasördür. .code 18 Build Tools çalışan bir örnek oluşturur ve paketler:

```
dotcode extension new me.my-extension
dotcode extension pack my-extension
```

`.code18ext` dosyasını **Dosyadan yükle** ile yükleyin. Biçim, API ve uzantıyı listeye ekleme, [.code 18 LTS deposundaki](https://github.com/sustawsenttechnologies/.code/tree/lts/extensions) `extensions/README.md` dosyasında anlatılır.
