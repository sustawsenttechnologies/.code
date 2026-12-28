# Deno

Deno; yerleşik tür denetimi, biçimlendirme ve testler içeren bir JavaScript ve TypeScript çalışma zamanıdır. TypeScript'i ayrı bir derleme adımı olmadan doğrudan çalıştırır.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Deno** öğesini seçin. .code 18 LTS, Windows x64 için en son sürümü GitHub'dan (yaklaşık 45 MB) indirir ve yayımlanan SHA-256 sağlama toplamıyla doğrular.

## Proje oluşturma

[Bir Deno uygulaması oluşturun](code18:new/deno-app). Şablon, `deno.json` ve `prompt()` ile bir ad sorup yanıt yazdıran `main.ts` dosyasını içerir.

JSR veya npm paketlerini bir belirticiyle içe aktarın, örneğin:

```ts
import { assertEquals } from "jsr:@std/assert";
```

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. `deno.json` veya `deno.jsonc` içeren bir klasör Deno projesi olarak derlenir. .code 18 LTS:

1. Tür hatalarını bildirmek için giriş dosyasında `deno check` çalıştırır.
2. Proje dosyalarını kapsayıcıya kopyalar.

Giriş dosyası açık dosyadır ya da `main.ts`, `mod.ts`, `src\main.ts` ve `main.js` dosyalarından ilk bulunandır.

Tür hataları kodları ve konumlarıyla birlikte **Hata Listesi**'nde görünür.

> **Önemli** Programlar `deno run -A` ile çalıştırılır; bu da tüm izinleri (dosyalar, ağ, ortam ve alt işlemler) verir. Yalnızca güvendiğiniz kaynaklardan gelen kapsayıcıları çalıştırın.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı, onu çalıştıran bilgisayarda **Deno** gerektirir. Redistributable, ilk ihtiyaç duyulduğunda yüklemeyi önerir. Uzak içe aktarmalar ilk çalıştırmada indirilir ve önbelleğe alınır.

## Daha fazla bilgi

* [Deno belgeleri](https://docs.deno.com)
* [Deno standart kitaplığı (JSR)](https://jsr.io/@std)
* [İzinler](https://docs.deno.com/runtime/fundamentals/security/)
