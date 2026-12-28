# TypeScript

TypeScript, JavaScript'e statik türler ekler. .code 18 LTS, TypeScript'i yerel TypeScript derleyicisiyle JavaScript'e derler ve sonucu Node.js ile çalıştırır.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **TypeScript** öğesini seçin. .code 18 LTS, derleyicinin yerel Windows derlemesini npm'den (yaklaşık 12 MB) indirir ve programları çalıştırmak için [Node.js](code18:topic/node) da yükler.

## Proje oluşturma

[Bir TypeScript uygulaması oluşturun](code18:new/typescript-console). Şablon şunları içerir:

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json`, `strict` modunu açar, ES2022'yi hedefler ve `rootDir` değeri `src` olarak ayarlanmış şekilde Node.js modül çözümlemesini kullanır.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın.

* **`tsconfig.json` varsa** .code 18 LTS, `tsc -p tsconfig.json` çalıştırır ve JavaScript'i kapsayıcıya yazar. Program `src\main.ts`, `src\index.ts`, `main.ts` veya `index.ts` dosyasından ya da açık dosyadan başlar.
* **`tsconfig.json` yoksa** açık dosya `--strict --target es2022 --module nodenext` ile derlenir.

Tür hataları `TS2322` gibi kodlarıyla birlikte **Hata Listesi**'nde görünür ve derlemeyi durdurur.

> **Not** Klasör `package.json` da içeriyorsa [Node.js](code18:topic/node) projesi olarak derlenir. `tsc` çalıştıran bir `build` betiği ekleyin ve `main` değerini derlenen dosya olarak ayarlayın.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı JavaScript içerir ve onu çalıştıran bilgisayarda **Node.js** gerektirir. Redistributable, ilk ihtiyaç duyulduğunda yüklemeyi önerir.

## Sorun giderme

**Cannot find name 'process' or 'require'.**
`package.json` içeren bir projede Node.js tür tanımlarını yükleyin (`npm install --save-dev @types/node`) veya `node:` modülleriyle `import` kullanın.

**TS5110: Option 'module' must be set to 'NodeNext'.**
`tsconfig.json` içinde hem `module` hem de `moduleResolution` değerini `nodenext` olarak ayarlayın.

## Daha fazla bilgi

* [TypeScript el kitabı](https://www.typescriptlang.org/docs/handbook/intro.html)
* [tsconfig başvurusu](https://www.typescriptlang.org/tsconfig/)
* [Node.js ile TypeScript](https://nodejs.org/learn/typescript/introduction)
