# LLVM / Clang (MinGW)

llvm-mingw; Clang, LLD ve MinGW-w64 üst bilgileri ile kitaplıklarına dayanan, Windows için eksiksiz bir C ve C++ araç zinciridir. Visual Studio bileşenleri gerektirmez, bu yüzden .code 18 LTS'de C ve C++ programları derlemenin en hızlı yoludur.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **LLVM / Clang (MinGW)** öğesini seçin. .code 18 LTS en son x86-64 sürümünü (yaklaşık 175 MB) indirir ve yukarıdaki klasöre çıkarır. Sistem geneline hiçbir şey yüklenmez.

## Proje oluşturma

| Şablon | İçerik |
|---|---|
| [Konsol Uygulaması (C++)](code18:new/cpp-console) | Bir satır okuyup yanıt yazan `main.cpp` |
| [Windows Masaüstü Uygulaması (C++)](code18:new/cpp-win32) | `wWinMain`, bir pencere sınıfı ve ileti döngüsü içeren `main.cpp` |
| [Konsol Uygulaması (C)](code18:new/c-console) | `main.c` |

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. [MSVC Build Tools](code18:topic/msvc) yüklü değilse .code 18 LTS, proje klasöründeki tüm `.c` ve `.cpp` dosyalarını Clang ile derler:

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* C++ dosyaları C++20, C dosyaları C17 olarak derlenir.
* `-static`, C ve C++ çalışma zamanlarını programa ekler; böylece program MinGW DLL'lerine bağımlı olmaz.
* `WinMain` veya `wWinMain` içeren bir program `-mwindows` ile bağlanır. `wWinMain` ve `wmain`, `-municode` ekler.
* Yaygın Windows kitaplıkları (`user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`) otomatik olarak bağlanır.
* Debug yapılandırması `-O2` yerine `-g` kullanır.

Uyarılar ve hatalar dosya, satır ve sütunla birlikte **Hata Listesi**'nde görünür.

MSVC de yüklüyse .code 18 LTS MSVC'yi kullanır. Projelerinizi Clang'in derlemesini istiyorsanız MSVC'yi **Araçlar > Diller ve Araçlar** üzerinden kaldırın.

## Başka bilgisayarlarda çalıştırma

Program, ek DLL gerektirmeyen yerel bir Windows yürütülebilir dosyasıdır. Diğer bilgisayarda yalnızca Redistributable gerekir.

## Sorun giderme

**Bir Windows işlevine undefined reference.**
Kitaplığı Clang'in tanıdığı bir pragma ile bağlayın veya işlevi bildiren üst bilgiyi ekleyin. Örneğin `PlaySound` için `#pragma comment(lib, "winmm")`.

**fatal error: 'file.h' file not found.**
Üst bilgileri proje klasöründe tutun ve göreli bir yolla ekleyin.

## Daha fazla bilgi

* [Clang belgeleri](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [C++ başvurusu](https://en.cppreference.com)
