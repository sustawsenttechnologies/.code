# Zig

Zig, genel amaçlı bir sistem dili ve araç zinciridir. Derleyicisi Zig kodunu derler ve her hedef için C ve C++ da derleyebilir; bu yüzden .code 18 LTS onu C ve C++ projeleri için üçüncü seçenek olarak kullanır.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Zig** öğesini seçin. .code 18 LTS, Windows x64 için en son kararlı sürümü ziglang.org'dan (yaklaşık 95 MB) indirir ve yukarıdaki klasöre çıkarır.

## Proje oluşturma

[Bir Zig yürütülebilir dosyası oluşturun](code18:new/zig-console). Şablon, `std.debug.print` ile bir selamlama yazdıran tek bir `main.zig` dosyası içerir.

Zig henüz 1.0 sürümüne ulaşmadı ve standart kitaplık sürümler arasında değişir. Şablon yalnızca birkaç sürümdür değişmeyen işlevleri kullanır.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın.

* **`build.zig` yoksa** .code 18 LTS, `main.zig` dosyasını (veya `src\main.zig` ya da açık dosyayı) derler:

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **`build.zig` varsa** .code 18 LTS, `zig build -Doptimize=ReleaseSmall` çalıştırır ve derleme betiğinin yüklediği yürütülebilir dosyayı paketler. Derleme betiği `b.installArtifact(exe)` çağırmalıdır.

Debug yapılandırması, güvenlik denetimlerini ve hata ayıklama bilgilerini koruyan `-O Debug` kullanır.

## C ve C++ derlemek için Zig kullanma

MSVC ve Clang yüklü değilse C ve C++ projeleri `x86_64-windows-gnu` hedefi için `zig cc` ve `zig c++` ile derlenir. Tüm C ve C++ derlemeleri için geçerli seçenekler için [MSVC Build Tools](code18:topic/msvc) sayfasına bakın.

## Başka bilgisayarlarda çalıştırma

Zig programları yerel yürütülebilir dosyalardır. Diğer bilgisayarda yalnızca Redistributable gerekir.

## Sorun giderme

**zig build bir yürütülebilir dosya yüklemedi.**
`build.zig` içindeki `build` işlevine `b.installArtifact(exe);` ekleyin.

**Eski bir öğreticideki kod derlenmiyor.**
Zig sürümünüzün ({{version}}) sürüm notlarına bakın. G/Ç işlevleri gibi standart kitaplıktaki adlar sürümler arasında değişir.

## Daha fazla bilgi

* [Zig belgeleri](https://ziglang.org/documentation/master/)
* [Zig standart kitaplığı](https://ziglang.org/documentation/master/std/)
* [Zig öğrenin](https://ziglang.org/learn/)
