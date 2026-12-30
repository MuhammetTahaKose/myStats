# myStats

Odak seanslarını ve görevleri XP, seviye ve seriye çeviren, çevrimdışı çalışan kişisel bir Windows uygulaması. C#, .NET 10 ve WPF ile yazılıyor.

Proje yolun başında. v0.6.0 bir odak sayacı, görevler, mola, istatistikler, biten seansların geçmişi, XP, seviye ve seri içeriyor. Sürümlerde neyin değiştiği [CHANGELOG.md](CHANGELOG.md) dosyasında, sıradaki işler [Issues](https://github.com/MuhammetTahaKose/myStats/issues) sayfasında.

## İndir ve çalıştır

1. [Releases](https://github.com/MuhammetTahaKose/myStats/releases) sayfasından en yeni `.exe` dosyasını indir.
2. Dosyayı aç. Kurulum yoktur, .NET kurman da gerekmez. 64 bit Windows 11 gerekir.

Dosya dijital imzalı olmadığı için Windows ilk açılışta "bilinmeyen yayıncı" uyarısı gösterebilir.

## Nasıl kullanılır

1. **Görevler** ekranında yapacağın işi yaz ve büyüklüğünü seç.
2. **Sayaç** ekranında görevi ve süreyi (25, 50, 90 dakika veya özel) seç, "Başlat"a bas. Görev seçmek zorunlu değildir.
3. Seans bitince özette görevi tamamla. Önerilen molayı başlatabilir veya yeni seansa geçebilirsin.

Mola, çalışılan süre 50 dakikadan azsa 5, 90 dakikadan azsa 10, daha fazlaysa 15 dakikadır. Kaydedilmez ve XP vermez. Bitince yeni seans kendiliğinden başlamaz.

## XP, seviye ve seri

- **XP:** Çalışılan her tam dakika 3 XP verir, duraklamalar sayılmaz. 10 dakikadan kısa çalışma XP vermez. Erken bitirilen seans da dakikası kadar XP verir.
- **Görev XP'si:** Küçük görev 10, orta 25, büyük 60 XP verir. Tamamlanan görev geri alınınca XP'si de geri alınır.
- **Seviye:** N. seviyeye ulaşmak için toplam 25 x N x (N - 1) XP gerekir: 2. seviye 50, 5. seviye 500, 10. seviye 2.250 XP. Kaçan gün XP'yi ve seviyeyi düşürmez.
- **Seri:** Görevler seriyi etkilemez, en az bir seansın XP verdiği günler sayılır. Günün XP veren ilk seansı ayrıca 10 XP getirir.
- **Dinlenme günü:** Pazartesiden pazara her haftanın ilk kaçan günü seriyi korur ama sayıyı artırmaz. Aynı hafta ikinci kaçan gün seriyi bitirir.
- Seans, gece yarısını geçse bile başladığı güne yazılır.

## İstatistikler

- **Bu hafta:** Pazartesiden bugüne çalışılan süre ve günlere dağılımı
- **Ortalama seans ve en verimli saat:** Son 4 haftaya bakar. En verimli saat, en çok dakika çalışılan saattir.
- **Isı haritası:** Son 26 haftanın her günü bir karedir, çalışma arttıkça kare açılır.

## Pencere kapalıyken

- **Sistem tepsisi:** Seans veya mola varken pencereyi kapatınca uygulama saatin yanındaki simgede çalışmaya devam eder. Windows 11 yeni simgeleri oktaki gizli bölüme koyar, oradan görev çubuğuna sürüklenebilir.
- **Küçük sayaç:** Seans sürerken başka bir programa geçince ekranın üstünde görünür. Sürüklenir, üstüne gelince düğmeleri çıkar, çift tıklayınca pencere açılır.
- **Kısayol:** Ctrl+Alt+F9 her programdayken seansı başlatır, duraklatır veya sürdürür.
- **Bildirim:** Süre dolunca pencere önde değilse Windows bildirimi çıkar.

## Verilerin nerede duruyor

Seansların ve görevlerin yalnızca kendi bilgisayarında, şu dosyada durur:

```
%LOCALAPPDATA%\myStats\mystats.db
```

Klasörü açmak için `%LOCALAPPDATA%\myStats` yazısını Dosya Gezgini'nin adres çubuğuna yapıştır.

- Veri `.exe` dosyasından ayrıdır. `.exe` dosyasını silmek, taşımak veya yeni sürümle değiştirmek onları silmez.
- Yeni sürüm eski dosyayı ilk açılışta günceller, kayıtların yerinde kalır. Güncellemeden önceki hali aynı yerdeki `yedekler` klasörüne kopyalanır. Güncellenen dosya daha eski bir sürümle açılmaz.
- Yedek almak için uygulamayı kapat ve `mystats.db` dosyasını başka bir yere kopyala.
- Kod `dotnet run` ile çalıştırılınca veri ayrı bir klasöre, `%LOCALAPPDATA%\myStats-dev` içine yazılır. Denemeler böylece gerçek seanslara karışmaz.

## Geliştirme ortamı

Projeyi kendi bilgisayarında açmak için Windows 11 ve şu üç araç gerekir:

| Araç | Ne işe yarar |
|---|---|
| Git | Kodu indirir ve değişiklik geçmişini tutar |
| .NET 10 SDK | C# kodunu derler, test eder ve çalıştırır |
| Visual Studio 2026 | Kodun ve ekranların düzenlendiği program (IDE). Community sürümü ücretsizdir |

### 1. Araçları kur

PowerShell'i aç ve komutları sırayla çalıştır. Zaten kurulu olanı atla.

```powershell
winget install --id Git.Git -e
```

```powershell
winget install --id Microsoft.DotNet.SDK.10 -e
```

```powershell
winget install --id Microsoft.VisualStudio.Community -e
```

### 2. WPF bileşenini ekle

1. Başlat menüsünden **Visual Studio Installer** programını aç.
2. Visual Studio Community 2026'nın yanındaki **Modify** (Değiştir) düğmesine bas.
3. **.NET desktop development** (.NET masaüstü geliştirme) kutusunu işaretle ve kurulumu tamamla.

Visual Studio 2022 yeterli değildir, .NET 10 projelerini desteklemez.

### 3. Kurulumu kontrol et

Yeni bir PowerShell penceresi aç. Eski pencere yeni kurulan komutları görmeyebilir.

```powershell
git --version
```

```powershell
dotnet --list-sdks
```

```powershell
dotnet new list wpf
```

İlk komut Git sürümünü yazmalı. İkincinin listesinde `10.0` ile başlayan bir satır, üçüncünün listesinde kısa adı `wpf` olan bir şablon bulunmalı.

### 4. Kodu indir

```powershell
git clone https://github.com/MuhammetTahaKose/myStats.git
```

İnen `myStats` klasörünü Visual Studio 2026 ile aç.

### 5. Çalıştır, test et, yayın dosyasını üret

```powershell
dotnet run --project src/MyStats.App
```

```powershell
dotnet test
```

```powershell
dotnet publish src/MyStats.App -c Release -r win-x64 --self-contained true -o publish
```

Son komut `publish` klasörüne .NET'i de içeren tek bir `.exe` yazar. Bu dosya `dotnet run` komutundan farklı olarak gerçek veri klasörünü, `myStats` klasörünü kullanır.
