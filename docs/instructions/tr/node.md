# Node.js

Node.js, JavaScript'i tarayıcı dışında çalıştırır. .code 18 LTS onu JavaScript programlarını denetlemek ve çalıştırmak, `npm` çalıştırmak ve TypeScript programlarının çalışma zamanı olarak kullanır.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Node.js** öğesini seçin. .code 18 LTS, Windows x64 için geçerli LTS sürümünü nodejs.org'dan (yaklaşık 34 MB) indirir ve yukarıdaki klasöre çıkarır. `npm` dahildir.

`PATH` üzerindeki bir Node.js yüklemesi algılanır ve kullanılır.

## Proje oluşturma

[Bir Node.js uygulaması oluşturun](code18:new/node-console). Şablon şunları içerir:

```
package.json
index.js
.gitignore
```

`index.js`, `node:readline/promises` ile bir ad sorar ve yanıt yazdırır.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. `package.json` içeren bir klasör için .code 18 LTS:

1. `package.json` bir `build` betiği içeriyorsa `npm install` ve `npm run build` çalıştırır.
2. Her `.js`, `.mjs` ve `.cjs` dosyasının sözdizimini `node --check` ile denetler.
3. Proje dosyalarını kapsayıcıya kopyalar. `node_modules` atlanır; `dist`, `build` ve `out` klasörleri korunur.
4. Yalnızca üretim bağımlılıklarının eklenmesi için `npm install --omit=dev` çalıştırır.

Program `package.json` içindeki `main` alanından veya `index.js` dosyasından başlar.

Sözdizimi hataları **Hata Listesi**'nde görünür. İşlenmeyen bir çalışma zamanı özel durumu, yığın izlemesindeki dosyaya ve satıra götürür.

> **Not** `bunfig.toml` veya `bun.lock` içeren bir klasör [Bun](code18:topic/bun) projesi, `deno.json` içeren bir klasör ise [Deno](code18:topic/deno) projesi olarak derlenir.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı, onu çalıştıran bilgisayarda **Node.js** gerektirir. Redistributable, ilk ihtiyaç duyulduğunda yüklemeyi önerir.

## Sorun giderme

**npm install bir ağ hatasıyla başarısız oluyor.**
npm paketleri registry.npmjs.org'dan indirir. Bağlantıyı ve varsa proxy ayarlarını denetleyin, ardından yeniden derleyin.

**Cannot find module.**
Paketi `devDependencies` yerine `package.json` içindeki `dependencies` altına ekleyin. Geliştirme bağımlılıkları kapsayıcıya eklenmez.

## Daha fazla bilgi

* [Node.js belgeleri](https://nodejs.org/docs/latest/api/)
* [Node.js öğrenin](https://nodejs.org/learn)
* [npm belgeleri](https://docs.npmjs.com)
* [JavaScript başvurusu (MDN)](https://developer.mozilla.org/docs/Web/JavaScript)
