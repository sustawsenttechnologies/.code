# Python

Python, kapsamlı bir standart kitaplığa sahip genel amaçlı bir dildir. .code 18 LTS'in kendi Python derleyicisi vardır: yorumları ve kullanılmayan kodu kaldırır ve projenin modüllerini doğrudan dosyadan başlayan bir kapsayıcıya paketler.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **Python** öğesini seçin. .code 18 LTS, Windows x64 için resmi CPython paketini nuget.org'dan (yaklaşık 22 MB) indirir ve yukarıdaki klasöre çıkarır. Python, Windows'a kaydedilmez ve `PATH` değiştirilmez.

Mevcut bir Python 3.8 veya üzeri algılanır ve kullanılır. .code 18 LTS şu sırayla arar:

1. `python.exe` dosyasının tam yoluna ayarlanmış `CODE18_PYTHON` ortam değişkeni.
2. .code 18 LTS'in yüklediği Python.
3. python.org'dan yüklenenler dahil, Windows'a kayıtlı yüklemeler (PEP 514).
4. `py` başlatıcısı ve `PATH`.

## Proje oluşturma

[Bir Python uygulaması oluşturun](code18:new/python-console). Şablon, bir ad sorup yanıt yazdıran `main.py` dosyasını içerir.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. Program açık dosyadan ya da `__main__.py`, `main.py` veya `app.py` dosyasından başlar. Kapsayıcı, proje klasörünün adını alır.

Derleyici:

1. Giriş dosyasından başlayarak içe aktarmaları izler ve proje klasörüne ait her modülü ve paketi paketler.
2. Yorumları, docstring'leri ve boş satırları kaldırır ve girintiyi kısaltır.
3. Hiç kullanılmayan işlevleri ve sınıfları çıkarır.

Sözdizimi hataları, herhangi bir şey çalışmadan önce **Hata Listesi**'nde görünür. Çalışma zamanı özel durumu, traceback'teki satıra götürür.

Debug yapılandırması satır numaralarını değiştirmez; böylece traceback'ler kaynakla tam olarak eşleşir.

### Derleyicinin neyi kaldırdığını denetleme

Yalnızca `getattr`, `globals()`, `eval` veya benzerleri aracılığıyla ulaşılan kod algılanır ve onu kullanan modül bütün olarak paketlenir. Daha fazla denetime ihtiyacınız olduğunda şu yorumları kullanın:

| Yorum | Etki |
|---|---|
| `# c18: keep` | Bir işlevi veya sınıfı tanımlayan satırda ya da üstündeki satırda: hiçbir yer çağırmasa bile onu korur. |
| `# c18: no-shake` | Bir modülün herhangi bir yerinde: o modüldeki her şeyi korur. |
| `# c18: no-split` | Bir işlevi tanımlayan satırda ya da üstündeki satırda: `.code18` kapsayıcısında işlevi ilk çağrıda yüklemek yerine kendi modülünde tutar. |

### pip paketleri

Yalnızca proje klasöründeki modüller paketlenir. `requests` veya `numpy` gibi `pip` ile yüklenen paketler çalışma zamanında Python yüklemesinden içe aktarılır. Programı çalıştıran bilgisayarda aynı paketler bulunmalıdır.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı, onu çalıştıran bilgisayarda **Python 3.8 veya üzeri** gerektirir. Redistributable, ilk ihtiyaç duyulduğunda Python'u yüklemeyi önerir.

## Sorun giderme

**pip ile yüklenen bir paket için ModuleNotFoundError.**
Paket, .code 18 LTS'in kullandığından farklı bir Python için yüklenmiş. Bu sayfanın üst kısmındaki sürümü denetleyin, ardından `"{{exe}}" -m pip install <package>` çalıştırın.

**Çalışma zamanında bir işlev eksik.**
Derleyici, ona başvuru bulamadığı için onu kaldırdı. İşlevi tanımlayan satıra `# c18: keep` ekleyin.

## Daha fazla bilgi

* [Python öğreticisi](https://docs.python.org/tr/3/tutorial/)
* [Python standart kitaplığı](https://docs.python.org/tr/3/library/)
* [Python dil başvurusu](https://docs.python.org/tr/3/reference/)
* [Python Package Index](https://pypi.org)
