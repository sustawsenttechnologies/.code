# Rust

Rust, çöp toplayıcı olmadan hızlı yerel kod üreten bir sistem programlama dilidir. .code 18 LTS kararlı araç zincirini rustup ile yükler ve projeleri Cargo ile derler.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Rust** öğesini seçin. .code 18 LTS resmi `rustup-init.exe` dosyasını çalıştırır ve kararlı araç zincirini yukarıdaki klasöre yükler (yaklaşık 260 MB indirme). `PATH` ve kullanıcı profiliniz değiştirilmez.

* [MSVC Build Tools](code18:topic/msvc) yüklüyse Rust, `x86_64-pc-windows-msvc` araç zincirini ve Microsoft bağlayıcısını kullanır.
* Aksi halde başka hiçbir şey gerektirmeyen bağımsız `x86_64-pc-windows-gnu` araç zincirini kullanır.

`%USERPROFILE%\.cargo` içindeki bir Rust yüklemesi algılanır ve kullanılır.

## Proje oluşturma

[Bir Rust programı oluşturun](code18:new/rust-console). Şablon şunları içerir:

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml` 2024 sürümünü kullanır. Bağımlılıkları `[dependencies]` altına ekleyin:

```toml
[dependencies]
rand = "0.9"
```

Cargo bunları sonraki derlemede crates.io'dan indirir.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. .code 18 LTS şunu çalıştırır:

```
cargo build --release --message-format=short
```

ve `target\release\<name>.exe` dosyasını yanındaki DLL'lerle birlikte `bin\Release` klasörüne kopyalar (bu çıktı biçimi seçiliyse `<name>.code18` içine paketlenir). Program adı `Cargo.toml` içindeki `[[bin]] name` veya `[package] name` değerinden gelir.

Derleyici hataları `E0308` gibi kodlarıyla birlikte **Hata Listesi**'nde görünür. Debug yapılandırması `cargo build` komutunu `--release` olmadan çalıştırır.

`Cargo.toml` olmayan tek bir `.rs` dosyası doğrudan `rustc` ile derlenir.

### Windows uygulamaları

Örneğin bir GUI crate'i ile konsol penceresi olmayan bir program derlemek için `src\main.rs` dosyasının başına şu satırı ekleyin:

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS bunu algılar ve programı pencereli uygulama olarak çalıştırır.

## Başka bilgisayarlarda çalıştırma

Rust programları yerel yürütülebilir dosyalardır. Diğer bilgisayarda yalnızca Redistributable gerekir.

## Sorun giderme

**error: linker `link.exe` not found.**
MSVC araç zinciri seçilmiş ancak Build Tools kaldırılmış. GNU araç zincirine geçmesi için Rust'ı **Araçlar > Diller ve Araçlar** üzerinden yeniden yükleyin veya MSVC Build Tools'u yükleyin.

**İlk derleme uzun sürüyor.**
Cargo her bağımlılığı bir kez derler. Sonraki derlemeler `target` klasöründeki sonuçları yeniden kullanır.

**Program panic verdi.**
**Hata Listesi**, panic iletisindeki dosya ve satırı gösterir. Koda gitmek için çift tıklayın. Nedeni ararken taşma denetimlerini ve hata ayıklama onaylarını etkin tutmak için Debug yapılandırmasıyla derleyin.

## Daha fazla bilgi

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [Standart kitaplık](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)
