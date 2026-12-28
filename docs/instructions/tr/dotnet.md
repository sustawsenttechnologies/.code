# .NET SDK

.NET SDK; C#, F# ve Visual Basic projelerini (konsol uygulamaları, Windows Forms uygulamaları ve WPF uygulamaları) derler. .code 18 LTS `dotnet publish` komutunu çalıştırır ve yayımlanan uygulamayı bir kapsayıcıya paketler.

| | |
|---|---|
| Sürüm | {{version}} |
| Konum | `{{path}}` |

## Yükleme

Bu sayfanın üst kısmındaki **Yükle** seçeneğini belirleyin veya **Araçlar > Diller ve Araçlar** menüsünü açıp **.NET SDK** öğesini seçin. .code 18 LTS geçerli uzun süreli destek sürümünü yükler (yaklaşık 290 MB indirme, diskte 850 MB). Sistem genelindeki .NET yüklemesi değiştirilmez.

Örneğin Visual Studio ile `C:\Program Files\dotnet` konumuna önceden yüklenmiş bir .NET SDK algılanır ve kullanılır.

## Proje oluşturma

| Şablon | İçerik |
|---|---|
| [Konsol Uygulaması (C#)](code18:new/csharp-console) | Bir satır okuyup yanıt yazan `Program.cs` |
| [Windows Forms Uygulaması (C#)](code18:new/csharp-winforms) | Kodda oluşturulan bir metin kutusu ve düğme içeren `MainForm.cs` |
| [WPF Uygulaması (C#)](code18:new/csharp-wpf) | Arka plan kodlu `MainWindow.xaml` |
| [Konsol Uygulaması (F#)](code18:new/fsharp-console) | `Program.fs` |
| [Windows Forms Uygulaması (Visual Basic)](code18:new/vb-winforms) | Bir metin kutusu ve düğme içeren `MainForm.vb` |

Şablonlar bu bilgisayarda yüklü en yeni .NET sürümünü hedefler.

`.csproj`, `.fsproj` veya `.vbproj` dosyası içeren mevcut bir klasörü de açabilirsiniz.

## Derleme ve çalıştırma

<kbd>F5</kbd> tuşuna basın. .code 18 LTS şunu çalıştırır:

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

Çıktı `bin\Release` klasörüne yazılır (bu çıktı biçimi seçiliyse `<Ad>.code18` içine paketlenir). C#, F# veya Visual Basic derleyici hataları `CS0103` gibi kodlarıyla birlikte **Hata Listesi**'nde görünür.

* **Konsol uygulamaları** (`<OutputType>Exe</OutputType>`) **Çıktı** penceresinde çalışır. Giriş satırına yazdığınız metin `Console.ReadLine` öğesine gider.
* **Windows Forms ve WPF uygulamaları** (`<OutputType>WinExe</OutputType>`) kendi penceresini açar. `Console.WriteLine` veya `Debug.WriteLine` ile yazdıkları yine de **Çıktı** penceresinde görünür.

Proje dosyasında listelenen paketler (`<PackageReference>`) ilk derlemede NuGet'ten geri yüklenir ve kapsayıcıya eklenir.

> **Not** Sınıf kitaplıkları (`<OutputType>Library</OutputType>`) tek başına kapsayıcıya paketlenemez. Kitaplığa bir uygulama projesinden başvurun ve uygulamayı derleyin.

Klasörde birden fazla proje dosyası varsa .code 18 LTS alfabetik sıradaki ilk dosyayı derler. Çözüm dosyaları (`.sln`) kullanılmaz.

## Başka bilgisayarlarda çalıştırma

Kapsayıcı çerçeveye bağımlıdır: onu çalıştıran bilgisayarda **.NET Masaüstü Çalışma Zamanı** gerekir. Redistributable, ilk ihtiyaç duyulduğunda bunu yüklemeyi önerir. Derleme `RollForward=LatestMajor` ayarladığı için .NET 8 için derlenen bir program daha yeni bir çalışma zamanıyla da çalışır.

## Sorun giderme

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
Proje, yüklü SDK'dan daha yeni bir .NET sürümünü hedefliyor. En yeni SDK'yı yükleyin veya proje dosyasındaki `<TargetFramework>` değerini elinizdeki bir sürüme, örneğin `net8.0-windows` olarak değiştirin.

**Windows Forms tasarımcısı yok.**
.code 18 LTS formları kod olarak düzenler. Şablonda olduğu gibi denetimleri formun oluşturucusunda oluşturup yerleştirin.

**Bir WPF veya Windows Forms uygulaması başlamıyor ve hiçbir şey görünmüyor.**
**Çıktı** penceresine bakın. İlk pencere açılmadan önce oluşan bir özel durum orada yazdırılır ve yığın izlemesi satırı içeriyorsa **Hata Listesi** o satıra götürür.

## Daha fazla bilgi

* [.NET belgeleri](https://learn.microsoft.com/dotnet/)
* [C# kılavuzu](https://learn.microsoft.com/dotnet/csharp/)
* [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [F# kılavuzu](https://learn.microsoft.com/dotnet/fsharp/)
* [Visual Basic kılavuzu](https://learn.microsoft.com/dotnet/visual-basic/)
