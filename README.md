# myStats

[![Testler](https://github.com/MuhammetTahaKose/myStats/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/MuhammetTahaKose/myStats/actions/workflows/tests.yml)

Odak seanslarını ve görevleri XP, seviye ve seriye çeviren, çevrimdışı çalışan kişisel bir Windows uygulaması. C#, .NET 10 ve WPF ile yazılıyor.

Sürümlerde neyin değiştiği [CHANGELOG.md](CHANGELOG.md) dosyasında, sıradaki işler [Issues](https://github.com/MuhammetTahaKose/myStats/issues) sayfasında.

| | |
|---|---|
| ![Süren seans: kırmızı halka ve kalan süre](docs/images/sayac.png) | ![Seans sonu özeti: kazanılan XP ve mola düğmesi](docs/images/ozet.png) |
| ![Görev listesi](docs/images/gorevler.png) | ![Haftalık süre, saat dağılımı ve ısı haritası](docs/images/istatistik.png) |

Görüntülerdeki kayıtlar deneme için uydurulmuştur.

## Kur

64 bit Windows 11 gerekir. .NET kurman gerekmez.

1. [Releases](https://github.com/MuhammetTahaKose/myStats/releases) sayfasından en yeni sürümün `-kurulum.exe` dosyasını indir ve aç.
2. Kurulum yönetici izni istemez, uygulamayı Başlat menüsüne ekler.

Kurmak istemezsen aynı sayfadaki `-win-x64.exe` dosyasını indirip doğrudan açabilirsin. İkisi aynı uygulamadır ve aynı kayıtları kullanır.

Dosyalar dijital imzalı olmadığı için Windows ilk açılışta "bilinmeyen yayıncı" uyarısı gösterebilir.

- **Güncellemek:** Yeni sürümün kurulum dosyasını aç. Uygulama açıksa önce kapatılır, süren seans kaybolmaz.
- **Kaldırmak:** Windows Ayarları'nda "Yüklü uygulamalar" listesinden kaldır. Kayıtların silinmez.

## Nasıl kullanılır

1. **Görevler** ekranında yapacağın işi yaz ve büyüklüğünü seç.
2. **Sayaç** ekranında görevi ve süreyi (25, 50, 90 dakika veya özel) seç, "Başlat"a bas. Görev seçmek zorunlu değildir.
3. Seans bitince özette görevi tamamla. Önerilen molayı başlatabilir veya yeni seansa geçebilirsin.

Mola kaydedilmez ve XP vermez. Bitince yeni seans kendiliğinden başlamaz.

## Ayarlar

Değişiklikler hemen geçerli olur, kaydetmek gerekmez.

- **Günlük odak hedefi:** Varsayılan 60 dakikadır. Pencere genişken panodaki "Bugün" bölümü hedefe kalan süreyi gösterir. Hedefe ulaşmak ayrıca XP vermez.
- **Mola süresi:** 5, 10, 15 dakika veya otomatik. Otomatik mola, 50 dakikadan az çalışınca 5, 90 dakikadan az çalışınca 10, daha fazlasında 15 dakikadır.
- **Bildirim, küçük sayaç ve klavye kısayolu:** Her biri ayrı ayrı kapatılabilir.
- **Windows ile birlikte başla:** Kapalı gelir. Açılırsa uygulama oturum açılınca pencere göstermeden tepside başlar.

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
- **Gün seçme:** Haritada veya hafta grafiğinde bir güne tıkla. Kartlar ve hafta grafiği o haftayı, "Günün saatleri" o günü gösterir. "Genel görünüm" tuşu, boşluk veya aynı güne yeniden tıklamak seçimi kaldırır.

## Pencere kapalıyken

- **Sistem tepsisi:** Seans veya mola varken pencereyi kapatınca uygulama saatin yanındaki simgede çalışmaya devam eder. Windows 11 yeni simgeleri oktaki gizli bölüme koyar, oradan görev çubuğuna sürüklenebilir.
- **Küçük sayaç:** Seans sürerken başka bir programa geçince ekranın üstünde görünür. Sürüklenir, üstüne gelince düğmeleri çıkar, çift tıklayınca pencere açılır.
- **Kısayol:** Ctrl+Alt+F9, her programdayken seansı başlatır, duraklatır veya sürdürür.
- **Bildirim:** Süre dolunca pencere önde değilse Windows bildirimi çıkar.

## Verilerin nerede duruyor

Seansların ve görevlerin yalnızca kendi bilgisayarında, şu dosyada durur:

```
%LOCALAPPDATA%\myStats\mystats.db
```

Klasörü açmak için `%LOCALAPPDATA%\myStats` yazısını Dosya Gezgini'nin adres çubuğuna yapıştır.

- Veri uygulamadan ayrıdır. Uygulamayı kaldırmak veya güncellemek kayıtları silmez.
- Yeni sürüm eski dosyayı ilk açılışta günceller, kayıtların yerinde kalır. Güncellemeden önceki hali aynı yerdeki `yedekler` klasörüne kopyalanır. Güncellenen dosya daha eski bir sürümle açılmaz.
- Kod `dotnet run` ile çalıştırılınca veri ayrı bir klasöre, `%LOCALAPPDATA%\myStats-dev` içine yazılır. Denemeler böylece gerçek seanslara karışmaz.

## Yedekleme

**Ayarlar** ekranındaki **Yedek al** düğmesi bütün kayıtları ve ayarları seçtiğin yere tek dosya olarak yazar. Bilgisayar bozulursa diye yedeği başka bir diskte veya bulut klasöründe tut.

**Geri yükle** düğmesi kayıtların yerine yedektekileri koyar:

- Şimdiki kayıtların bir kopyası önce `yedekler` klasörüne alınır.
- Bozuk dosya, başka bir programın dosyası veya daha yeni bir sürümün yedeği kabul edilmez, kayıtların değişmez.
- Eski bir sürümün yedeği yüklenirken güncellenir.
- Seans veya mola sürerken kullanılamaz.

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

### 5. Çalıştır, test et, kurulum dosyasını üret

```powershell
dotnet run --project src/MyStats.App
```

```powershell
dotnet test
```

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

Son komut `publish` klasörüne iki dosya yazar: .NET'i de içeren tek bir `.exe` ve kurulum dosyası. Kurulum dosyasını üreten [Inno Setup](https://jrsoftware.org/isinfo.php) ilk çalıştırmada aynı klasöre indirilir, bilgisayarına kurulmaz. Üretilen `.exe`, `dotnet run` komutundan farklı olarak gerçek veri klasörünü, `myStats` klasörünü kullanır.

### 6. Otomatik testler

Gönderilen her dal, GitHub'da temiz bir Windows bilgisayarında derlenir ve bütün testler çalıştırılır. Adımlar [tests.yml](.github/workflows/tests.yml) dosyasında, sonuçlar [Actions](https://github.com/MuhammetTahaKose/myStats/actions) sayfasındadır. En üstteki rozet (badge) `main` dalının son durumunu gösterir.

### Klasörler

| Klasör | İçinde ne var |
|---|---|
| `src/MyStats.Domain` | Oyun kuralları: seans, XP, seviye, seri. Ekranı ve veritabanını bilmez |
| `src/MyStats.Data` | SQLite veritabanı ve migration dosyaları |
| `src/MyStats.App` | WPF ekranları ve view model'ler |
| `tests` | Üçünün testleri |
| `installer` | Kurulum dosyasını üreten betikler |
