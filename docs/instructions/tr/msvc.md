# MSVC Build Tools

MSVC, Microsoft'un bağlayıcı ve Windows SDK ile birlikte gelen C ve C++ derleyicisidir. .code 18 LTS bunu, Win32 masaüstü uygulamaları dahil C ve C++ programlarını derlemek için kullanır. Rust da yüklüyse MSVC bağlayıcısını kullanır ve [Swift](code18:topic/swift) programlarını bağlamak için ona ihtiyaç duyar.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **MSVC Build Tools** öğesini seçin. .code 18 LTS, Visual Studio Yükleyicisi'ni **C++ ile masaüstü geliştirme** iş yükü ve önerilen bileşenlerle başlatır.

* İndirme yaklaşık 2,6 GB'tır ve diskte yaklaşık 7 GB yer kaplar.
* Build Tools tüm kullanıcılar için yüklenir. Windows yönetici izni ister.
* Build Tools, Visual Studio Yükleyicisi'nde kabul ettiğiniz Visual Studio lisans koşullarına tabidir.

C++ iş yüküne sahip Visual Studio 2017 veya üzeri zaten yüklüyse onun derleyicisi algılanır ve kullanılır.

> **İpucu** Yalnızca küçük C veya C++ programları derlemeniz gerekiyorsa [LLVM / Clang (MinGW)](code18:topic/llvm-mingw) çok daha küçük bir indirmedir ve aynı şablonları derler.

## Proje oluşturma

| Şablon | İçerik |
|---|---|
| [Konsol Uygulaması (C++)](code18:new/cpp-console) | Bir satır okuyup yanıt yazan `main.cpp` |
| [Windows Masaüstü Uygulaması (C++)](code18:new/cpp-win32) | `wWinMain`, bir pencere sınıfı ve ileti döngüsü içeren `main.cpp` |
| [Konsol Uygulaması (C)](code18:new/c-console) | `main.c` |

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. .code 18 LTS, proje klasöründeki ve alt klasörlerindeki tüm `.c` ve `.cpp` dosyalarını tek bir programa derler:

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* C++ dosyaları C++20, C dosyaları C17 olarak derlenir. Kaynak dosyalar UTF-8 olarak okunur.
* C çalışma zamanı statik olarak bağlanır (`/MT`), bu nedenle program Visual C++ Redistributable gerektirmez.
* `WinMain` veya `wWinMain` içeren bir program Windows uygulaması (`/SUBSYSTEM:WINDOWS`) olarak bağlanır. `wWinMain` ve `wmain` ayrıca `UNICODE` ve `_UNICODE` tanımlar.
* `user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32` ve `uuid` otomatik olarak bağlanır.
* Debug yapılandırması `/Od /Zi` kullanır.

`C2065` gibi derleyici hataları ve `LNK2019` gibi bağlayıcı hataları **Hata Listesi**'nde görünür.

Birden fazla C ve C++ derleyicisi yüklüyse .code 18 LTS önce MSVC'yi, sonra Clang'i, sonra Zig'i kullanır.

## Başka bilgisayarlarda çalıştırma

Program, C çalışma zamanını içeren yerel bir Windows yürütülebilir dosyasıdır. Diğer bilgisayarda yalnızca Redistributable gerekir.

## Sorun giderme

**LNK2019: unresolved external symbol.**
İşlev bildirilmiş ancak hiçbir kaynak dosyada tanımlanmamış ya da bağlanmamış bir kitaplıkta bulunuyor. Diğer Windows kitaplıkları için bir `#pragma comment(lib, "name.lib")` satırı ekleyin.

**C1083: Cannot open include file.**
Üst bilgi dosyaları proje klasöründe veya Windows SDK'da olmalıdır. `#include "..."` içinde kaynak dosyaya göre göreli bir yol kullanın.

**Program anlaşılmaz karakterler yazdırıyor.**
Kaynak dosyaları UTF-8 olarak kaydedin (.code 18 LTS varsayılanı) ve ASCII olmayan metin yazdırmadan önce `SetConsoleOutputCP(CP_UTF8)` çağrısı yapın.

## Daha fazla bilgi

* [Visual Studio'da C++](https://learn.microsoft.com/cpp/)
* [C dili başvurusu](https://learn.microsoft.com/cpp/c-language/)
* [Win32 masaüstü programlama](https://learn.microsoft.com/windows/win32/)
* [Derleyici seçenekleri](https://learn.microsoft.com/cpp/build/reference/compiler-options)
