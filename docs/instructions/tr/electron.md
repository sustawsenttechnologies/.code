# Electron

Electron, HTML, CSS ve JavaScript ile masaüstü uygulamaları oluşturur. Her uygulama bir Node.js ana işlemi ve bir veya daha fazla Chromium penceresi çalıştırır.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Electron** öğesini seçin. .code 18 LTS, Windows x64 için en son kararlı Electron'u GitHub'dan (yaklaşık 115 MB) indirir. Bir projeyi derlemek için `npm` amacıyla [Node.js](code18:topic/node) da gerekir; onu da birlikte seçin.

Projeler kendi Electron kopyalarını indirmez. Derlemeler sırasında .code 18 LTS `ELECTRON_SKIP_BINARY_DOWNLOAD=1` ayarlar ve programlar burada yüklü Electron ile çalışır.

## Proje oluşturma

[Bir Electron uygulaması oluşturun](code18:new/electron-app). Şablon şunları içerir:

| Dosya | Amaç |
|---|---|
| `package.json` | Ad, sürüm ve `"main": "main.js"`. `devDependencies` altında `electron` listelenir. |
| `main.js` | Ana işlem. Pencereyi oluşturur ve son pencere kapandığında çıkar. |
| `preload.js` | Electron, Chromium ve Node.js sürüm numaralarını `contextBridge` ile sayfaya iletir. |
| `index.html`, `styles.css`, `renderer.js` | Pencerede gösterilen sayfa. |

Pencere Electron varsayılanlarını korur: bağlam yalıtımı açık, Node.js tümleştirmesi kapalıdır ve `index.html` bir Content Security Policy ayarlar. Bu ayarları koruyun. Sayfa Node.js'e yalnızca `preload.js` dosyasının sunduğu işlevler aracılığıyla erişmelidir.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. `package.json` dosyası `dependencies` veya `devDependencies` altında `electron` listeliyorsa klasör Electron projesi olarak derlenir. .code 18 LTS:

1. `package.json` bir `build` betiği içeriyorsa `npm run build` çalıştırır.
2. Her JavaScript dosyasının sözdizimini `node --check` ile denetler.
3. Projeyi `node_modules` olmadan kapsayıcıya kopyalar.
4. Üretim bağımlılıklarını `npm install --omit=dev` ile yükler.

Uygulama kendi penceresini açar. Ana işlemin `console.log` ile yazdığı iletiler **Çıktı** penceresinde görünür. Sayfanın iletilerini görmek için geliştirici araçlarını ana işlemden açın:

```js
window.webContents.openDevTools();
```

## Başka bilgisayarlarda çalıştırma

Kapsayıcı, onu çalıştıran bilgisayarda **Electron** gerektirir. Redistributable ilk ihtiyaç duyulduğunda yüklemeyi önerir ve o bilgisayardaki tüm Electron programları aynı kopyayı paylaşır. Böylece her program küçük kalır: şablon birkaç kilobaytlık bir kapsayıcı üretir.

## Sorun giderme

**Pencere boş.**
`window.loadFile(...)` içindeki yolu denetleyin. Yollar, `package.json` dosyasını içeren klasöre göre görelidir.

**Sayfada require is not defined.**
Bağlam yalıtımında beklenen davranış budur. Node.js kodunu `main.js` veya `preload.js` dosyasına taşıyın ve `contextBridge` aracılığıyla çağırın.

## Daha fazla bilgi

* [Electron belgeleri](https://www.electronjs.org/docs/latest/)
* [İşlem modeli](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [Güvenlik denetim listesi](https://www.electronjs.org/docs/latest/tutorial/security)
* [Electron API](https://www.electronjs.org/docs/latest/api/app)
