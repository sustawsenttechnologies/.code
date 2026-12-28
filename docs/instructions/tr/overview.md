# .code 18 LTS ile başlarken

.code 18 LTS, bir projeyi dilin kendi derleyicisiyle derler ve olağan program dosyalarını `bin\<yapılandırma>` içine yazar (Python, `.py` dosyalarından çalışır). Araç çubuğunda **Yerel** yerine **.code18** veya **.code** seçerseniz sonuç ayrıca tek bir dosyada paketlenir; bu dosya .code 18 Redistributable yüklü her bilgisayarda çift tıklamayla çalışır.

## İlk projenizi oluşturun

1. **Dosya > Yeni Proje** seçeneğini seçin (<kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd>).
2. Bir şablon seçin. **Gerektirir ...** gösteren şablon, henüz yüklü olmayan bir dil veya araç gerektirir; eklemek için **Şimdi yükle** seçeneğini seçin.
3. Bir ad ve konum girin, ardından **Oluştur** seçeneğini seçin.
4. Derlemek ve çalıştırmak için <kbd>F5</kbd> tuşuna basın.

Program **Çıktı** penceresinde çalışır. Programa metin göndermek için alttaki giriş satırına yazın.

[C# konsol uygulaması oluştur](code18:new/csharp-console) · [Rust programı oluştur](code18:new/rust-console) · [C++ programı oluştur](code18:new/cpp-console)

## Derleme nasıl çalışır

Derleme sırasında .code 18 LTS proje klasöründeki dosyalara bakar ve bir derleyici seçer:

| Klasördeki dosyalar | .code 18 LTS derleyicisi | Çalışan araç |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` veya `main.zig` | Zig | `zig build` veya `zig build-exe` |
| `*.c`, `*.cpp` | C ve C++ | MSVC `cl`, Clang veya `zig cc` |
| `package.json` | Node.js veya Electron | `node --check` ve projede derleme betiği varsa `npm run build` |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` veya `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` ve `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | .code 18 LTS Python derleyicisi |
| `*.php`, `*.rb` | PHP, Ruby | `php -l` veya `ruby -wc` ile sözdizimi denetimi |

Derleyici hataları ve uyarıları **Hata Listesi**'nde görünür. Satıra gitmek için bir girişe çift tıklayın.

## Bir kapsayıcı biçimi seçin

| Biçim | Kullanım |
|---|---|
| `.code18` | Günlük derlemeler. Python programları her işlevi ilk çağrıda yükler, bu yüzden büyük programlar daha hızlı açılır. |
| `.code` | Dağıtım. En küçük dosya boyutu için sıkıştırılır. |

İki biçim de aynı programı içerir. Redistributable, bir kapsayıcıyı ilk çalıştırmada bir kez önbelleğe açar; sonraki çalıştırmalar doğrudan önbellekten başlar.

## Debug ve Release

| Yapılandırma | Ne değişir |
|---|---|
| Release | Derleyiciler programı en iyileştirir. Hata ayıklama bilgisi eklenmez. |
| Debug | İyileştirmeler kapalıdır ve hata ayıklama bilgisi korunur; hata iletileri ve yığın izleri doğru satırları gösterir. |

## Programları başka bilgisayarlarda çalıştırma

`.code` veya `.code18` dosyasını gönderin. Diğer bilgisayara .code 18 Redistributable'ı yükleyin ve dosyaya çift tıklayın. Yerel programlar başka bir şey gerektirmez; diğerleri kendi çalışma zamanlarını ister ve eksikse Redistributable yüklemeyi önerir.

| Dil | Diğer bilgisayarın gereksinimi |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | Hiçbir şey |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno veya Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python, PHP veya Ruby |

## Diller ve araçlar

Her dilin Yönergeler içinde bir sayfası vardır:

* Windows masaüstü: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* Yerel kod: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript ve web: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* Betik: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Java platformu: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* Çapraz platform: [Dart](code18:topic/dart)

Dil eklemek veya kaldırmak için **Araçlar > Diller ve Araçlar** seçeneğini seçin. [Diller ve Araçlar'ı aç](code18:tools)

.code 18 LTS'in indirdiği araçlar şuraya kaydedilir:

```
{{toolchains}}
```

Zaten yüklü araçlar algılanır ve bulundukları yerden kullanılır. .code 18 LTS dışında bir araç yükledikten sonra **Araçlar > Yüklü Araçları Yeniden Algıla** seçeneğini seçin.

## Klavye kısayolları

| Kısayol | Komut |
|---|---|
| <kbd>F5</kbd> | Derle ve çalıştır |
| <kbd>F6</kbd> veya <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>B</kbd> | Derle |
| <kbd>Shift</kbd>+<kbd>F5</kbd> | Durdur |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> | Yeni proje |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>O</kbd> | Klasör aç |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | Yönergeler |
| <kbd>F1</kbd> | Düzenleyici komut paleti |
