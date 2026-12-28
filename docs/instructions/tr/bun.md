# Bun

Bun; tek bir yürütülebilir dosyada JavaScript ve TypeScript çalışma zamanı, paket yöneticisi ve paketleyicidir. TypeScript'i doğrudan çalıştırır ve hızlı başlar.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Bun** öğesini seçin. .code 18 LTS, Windows x64 için en son sürümü GitHub'dan (yaklaşık 45 MB) indirir ve yayımlanan SHA-256 sağlama toplamıyla doğrular.

## Proje oluşturma

[Bir Bun uygulaması oluşturun](code18:new/bun-app). Şablon şunları içerir:

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml`, klasörü Bun projesi olarak işaretler. Bu dosya olmadan `package.json` içeren bir klasör [Node.js](code18:topic/node) projesi olarak derlenir.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. `bunfig.toml`, `bun.lock` veya `bun.lockb` içeren bir klasör Bun projesi olarak derlenir. .code 18 LTS:

1. Sözdizimi ve içe aktarma hatalarını bildirmek için `bun build <entry> --target=bun` çalıştırır. Paket atılır.
2. Proje dosyalarını kapsayıcıya kopyalar.
3. `package.json` üretim bağımlılıkları içeriyorsa bunları `bun install --production` ile yükler.

Giriş dosyası açık dosya, `package.json` içindeki `module` veya `main` alanı ya da `index.ts` dosyasıdır. Program `bun run <entry>` ile çalıştırılır.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı, onu çalıştıran bilgisayarda **Bun** gerektirir. Redistributable, ilk ihtiyaç duyulduğunda yüklemeyi önerir.

## Daha fazla bilgi

* [Bun belgeleri](https://bun.sh/docs)
* [Bun API'leri](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)
