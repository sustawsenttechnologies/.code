# PHP

PHP, en çok web geliştirmeyle bilinen bir betik dilidir. Komut satırı programlarını da çalıştırır ve .code 18 LTS onu bu şekilde kullanır.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **PHP** öğesini seçin. .code 18 LTS, geçerli x64 derlemesini windows.php.net'ten (yaklaşık 32 MB) indirir ve yukarıdaki klasöre çıkarır.

`PATH` üzerindeki bir `php.exe` algılanır ve kullanılır.

## Proje oluşturma

[Bir PHP betiği oluşturun](code18:new/php-script). Şablon, `fgets(STDIN)` ile standart girişten bir satır okuyup yanıt yazdıran `index.php` dosyasını içerir.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. .code 18 LTS:

1. Projedeki her `.php` dosyasının sözdizimini `php -l` ile denetler.
2. Proje dosyalarını kapsayıcıya kopyalar.

Program açık dosyadan ya da `index.php` veya `main.php` dosyasından başlar ve `php <entry>` ile çalıştırılır.

Ayrıştırma hataları **Hata Listesi**'nde görünür. Çalışma zamanı uyarıları ve işlenmeyen özel durumlar, PHP'nin bildirdiği dosyaya ve satıra götürür.

### Uzantılar

Windows için PHP derlemesi, `mbstring`, `openssl`, `curl` ve `pdo_sqlite` gibi uzantıları `ext` klasöründe DLL olarak içerir. Birini etkinleştirmek için PHP klasöründe `php.ini-development` dosyasını `php.ini` olarak kopyalayın ve `extension=` satırının önündeki `;` işaretini kaldırın:

```ini
extension_dir = "ext"
extension=mbstring
```

Programı çalıştıran bilgisayarda aynı `php.ini` ayarları gerekir.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı, onu çalıştıran bilgisayarda **PHP** gerektirir. Redistributable, ilk ihtiyaç duyulduğunda yüklemeyi önerir.

## Daha fazla bilgi

* [PHP kılavuzu](https://www.php.net/manual/tr/)
* [Komut satırında PHP](https://www.php.net/manual/tr/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)
