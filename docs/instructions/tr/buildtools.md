# .code 18 Build Tools

.code 18 Build Tools, .code 18 projelerini düzenleyici olmadan derler ve çalıştırır. İçinde `dotcode` derleyicisi ve yüklü tüm dillerin hazır olduğu iki komut satırı bulunur. Build Tools tüm kullanıcılar için `C:\Program Files\.code 18 Build Tools` klasörüne yüklenir.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme ve güncellemeler

Bu sayfanın üstündeki **Yükle** düğmesini seçin ya da **Araçlar > Diller ve araçlar** menüsünde **.code 18 Build Tools** seçeneğini işaretleyin. Setup da bunları **Diller ve araçlar** sayfasında sunar.

Daha yeni bir derleme yayımlandığında **Diller ve araçlar** onu yüklü sürümün yanında gösterir. Komut satırından:

```
dotcode buildtools status
dotcode buildtools update
```

Birden çok sürüm yan yana yüklü kalabilir: `dotcode buildtools use <sürüm>` aralarında geçiş yapar.

## Başlat menüsü

Başlat menüsündeki **.code 18 Build Tools** klasöründe iki kısayol vardır:

| Kısayol | Ne açar |
|---|---|
| **.code 18 Build Tools Command Prompt** | Yüklü tüm dillerin `PATH` içinde olduğu Komut İstemi'ni. |
| **.code 18 Build Tools PowerShell** | Yüklü tüm dillerin `PATH` içinde olduğu PowerShell'i. |

## En çok kullanılan komutlar

| Komut | Ne yapar |
|---|---|
| `help` | Tüm komutları listeler. `help <komut>` seçeneklerini ve örneklerini gösterir. |
| `new <şablon> <ad>` | Bir şablondan proje oluşturur. |
| `build` | Geçerli klasördeki projeyi derler. `build --code` onu ayrıca bir `.code` dosyasına paketler. |
| `build --all` | Klasördeki ve alt klasörlerdeki tüm projeleri, birkaçını aynı anda derler. `--changed` değişmeyenleri atlar. |
| `run <program>` | Bir `.code` ya da `.code18` programını bu pencerede çalıştırır. |
| `watch --run` | Bir dosya her değiştiğinde projeyi yeniden derler ve çalıştırır. |
| `doctor` | Build Tools'u, her dili, `PATH`'i ve Windows ayarlarını denetler ve neyin düzeltileceğini söyler. |
| `versions` | Yüklü tüm dilleri sürümleriyle gösterir. |
| `toolchains update` | .code 18 tarafından yüklenen dilleri günceller. `--check` yalnızca yenilikleri gösterir. |
| `config export` | Yüklü dilleri `.dotcodeconfig` dosyasına kaydeder. `config install` başka bir bilgisayarı bu dosyadan hazırlar. |
| `binary <file>` | Bir EXE veya DLL dosyasının içeriğini ve eksik DLL'leri gösterir. |

## Build Tools'u kaldırma

Windows Ayarları'ndaki **Uygulamalar ve özellikler** bölümünden **.code 18 Build Tools**'u kaldırın ya da `dotcode buildtools uninstall` yazın. .code 18'in yüklediği diller kalır.

Başlat menüsünde Build Tools'un bir kısayolu eksikse .code 18 Setup'ta **Onar**'ı çalıştırın.
