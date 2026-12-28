# Go

Go, Google'ın basit sözdizimi, hızlı derlemeleri ve kapsamlı standart kitaplığı olan derlenen bir dilidir. Go programları tek bir yerel yürütülebilir dosyaya derlenir.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Go** öğesini seçin. .code 18 LTS resmi Windows x64 arşivini go.dev'den (yaklaşık 80 MB) indirir ve yukarıdaki klasöre çıkarır. Sistemin geri kalanı için `GOROOT` ve `PATH` değiştirilmez.

`C:\Program Files\Go` içindeki veya `PATH` üzerindeki bir Go yüklemesi algılanır ve kullanılır.

## Proje oluşturma

[Bir Go modülü oluşturun](code18:new/go-console). Şablon şunları içerir:

```
go.mod
main.go
.gitignore
```

`go.mod` içindeki modül adı program adı olur. Bağımlılıkları bir `import` satırı ve `go.mod` içinde bir `require` satırıyla ekleyin veya proje klasöründeki bir terminalde `go get` çalıştırın.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. .code 18 LTS şunu çalıştırır:

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

`CGO_ENABLED=0` ile, `bin\Release` klasörüne (bu çıktı biçimi seçiliyse `<name>.code18` içine paketlenir).

* `-trimpath`, yerel klasör adlarını programdan kaldırır.
* `-ldflags="-s -w"`, Release derlemelerinde sembol tablosunu çıkarır. Debug yapılandırması bunu korur.
* `go.mod` içinde listelenen modüller ilk derlemede indirilir.

Derleyici hataları dosya, satır ve sütunla birlikte **Hata Listesi**'nde görünür. Çalışma zamanı panic'i, başarısız olan çağrının dosyasını ve satırını gösterir.

`go.mod` olmayan tek bir `.go` dosyası `go build <file>` ile derlenir.

## Başka bilgisayarlarda çalıştırma

Go programları yerel yürütülebilir dosyalardır. Diğer bilgisayarda yalnızca Redistributable gerekir.

## Sorun giderme

**go: cannot find main module.**
Üst klasörü değil, `go.mod` dosyasını içeren klasörü açın.

**cgo kullanan paketler derlenmiyor.**
Programların C derleyicisi veya C çalışma zamanı DLL'leri gerektirmemesi için cgo kapalıdır. Yalnızca Go ile yazılmış bir paket kullanın.

## Daha fazla bilgi

* [A Tour of Go](https://go.dev/tour/)
* [Go belgeleri](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [Standart kitaplık](https://pkg.go.dev/std)
