# Değişiklik günlüğü

Sürüm numaraları [Semantic Versioning](https://semver.org/lang/tr/) kuralına uyar: `BÜYÜK.KÜÇÜK.YAMA`.

## [1.1.0] - 2027-01-01

İstatistik ekranında artık bir gün seçilebiliyor: ekran o günü ve haftasını gösteriyor.

### Eklendi

- Isı haritasında veya hafta grafiğinde bir güne tıklayınca hafta grafiği ve üç kart o haftayı, "Günün saatleri" yalnızca o günü gösterir
- Seçim "Genel görünüm" tuşuyla, boşluğa veya aynı güne yeniden tıklayarak kaldırılır. Günler klavyeyle de seçilebilir
- Seçili gün haritada bir noktayla, hafta grafiğinde beyaz çubuk ve alt çizgiyle belli olur. Kırmızı yalnızca bugünün rengidir
- Isı haritasında ay ve gün adları

### Değişti

- İpuçları uygulamanın koyu görünümüne uyar

### Önceki sürümden geçiş

- Kayıt dosyasının yapısı değişmedi, bütün kayıtlar yerinde kalır.

### Bilinen sınırlar

- Seçilen günün seansları ve görevleri listelenmez, yalnızca süreler görünür.
- Yalnızca son 26 haftanın günleri seçilebilir.
- v1.0.0'da yazılan sınırlar sürüyor.

## [1.0.0] - 2026-12-31

Planlanan ilk sürümün bütün özellikleri tamamlandı: ayarlar, günlük hedef, yedekleme ve kurulum dosyası eklendi.

### Eklendi

- Ayarlar ekranı: mola süresi, bildirim, küçük sayaç ve klavye kısayolu. Değişiklikler hemen geçerli olur
- Günlük odak hedefi: panodaki "Bugün" bölümü hedefe kalan süreyi gösterir, hedef XP vermez
- Yedek alma ve geri yükleme. Geri yüklemeden önce şimdiki kayıtların kopyası `yedekler` klasörüne alınır
- Windows ile birlikte başlama seçeneği. Kapalı gelir, açılırsa uygulama tepside başlar
- Yönetici izni istemeyen kurulum dosyası. Tek dosyalık `.exe` de yayınlanmaya devam eder

### Düzeltildi

- Klavyeyle bir düğmeye basınca odak kaybolmuyor, görünen ilk düğmeye geçiyor
- Küçük pencerede istatistik ekranı klavyeyle kaydırılabiliyor
- Görev formunda Tab tuşu önce görevin adına gidiyor
- Tamamlanan görevlerin yazısı artık okunacak kadar belirgin
- XP kazandırmayan seansın bildiriminde "+0 XP" yazmıyor

### Önceki sürümden geçiş

- Kayıt dosyasına ayarlar tablosu eklenir, bütün kayıtlar yerinde kalır. Güncellemeden önceki hali `yedekler` klasörüne kopyalanır.
- Güncellenen dosya v0.6.0 veya daha eski bir sürümle açılmaz.

### Bilinen sınırlar

- Uygulama uzun süreli günlük kullanımda henüz sınanmadı. Hedef, 14 gün boyunca veri kaybı olmadan kullanmak.
- Klavye kısayolunun tuşları değiştirilemez.
- Küçük sayacın yeri, seçilen süre ve görev, uygulama kapanınca hatırlanmaz.
- Geçmişteki seanslar silinemez ve düzeltilemez, görevleri sonradan değiştirilemez.
- Yedek kendiliğinden düzenli olarak alınmaz, düğmeye basmak gerekir.
- Dosyalar dijital imzalı değildir.

## [0.6.0] - 2026-12-31

Uygulama artık pencere önde değilken de iş görüyor: sistem tepsisi, bildirim, küçük sayaç ve genel kısayol.

### Eklendi

- Sistem tepsisi simgesi: üstüne gelince kalan süre yazar, menüsünden seans başlatılır, duraklatılır ve uygulamadan çıkılır
- Süre dolunca Windows bildirimi, yalnızca pencere önde değilken
- Küçük sayaç: seans sürerken her şeyin üstünde durur, sürüklenir, üstüne gelince Duraklat ve Bitir çıkar
- Genel kısayol Ctrl+Alt+F9: seansı başlatır, duraklatır veya sürdürür
- Uygulamanın kendi simgesi

### Değişti

- Seans veya mola varken pencereyi kapatmak uygulamayı kapatmaz, tepsiye alır. Kapatmak için tepsi menüsünde "Çık" vardır.
- Uygulama açıkken yeniden açılırsa ikinci pencere açılmaz, ilki öne gelir.

### Önceki sürümden geçiş

- Kayıt dosyasının yapısı değişmedi, bütün kayıtlar yerinde kalır.

### Bilinen sınırlar

- Küçük sayaç, bildirim ve kısayol kapatılamaz, kısayol değiştirilemez.
- Küçük sayacın yeri, seçilen süre ve görev, uygulama kapanınca hatırlanmaz.
- Geçmişteki seanslar silinemez ve düzeltilemez, görevleri sonradan değiştirilemez.
- Uygulamanın içinden istendiğinde yedek alınamaz ve yedek geri yüklenemez.

## [0.5.0] - 2026-12-31

Çalışmanın dökümü geldi: haftalık süre, ortalama seans, en verimli saat ve ısı haritası.

### Eklendi

- İstatistik ekranı: bu haftanın süresi, son 4 haftanın ortalama seansı ve en verimli saati
- Haftanın günlerine ve günün saatlerine göre iki çubuk grafik
- Son 26 haftanın ısı haritası: her kare bir gün, çalışma arttıkça kare açılır
- Veritabanı güncellenmeden önce `%LOCALAPPDATA%\myStats\yedekler` klasörüne kendiliğinden yedek alınır

### Nasıl hesaplanır

- Hafta pazartesi başlar. Seans, gece yarısını geçse bile başladığı güne yazılır.
- En verimli saat, son 4 haftada en çok dakika çalışılan saattir. Saati aşan seans, dokunduğu saatlere paylaştırılır.
- Duraklamaların ne zaman olduğu kaydedilmediği için uzun duraklamalı seanslarda saat grafiği yaklaşıktır.

### Önceki sürümden geçiş

- Bütün kayıtlar yerinde kalır. Dosya güncellendikten sonra v0.4.0 ile açılamaz, güncellemeden önceki hali `yedekler` klasöründedir.

### Bilinen sınırlar

- Geçmişteki seanslar silinemez ve düzeltilemez, görevleri sonradan değiştirilemez.
- Seçilen süre ve görev, uygulama kapanınca hatırlanmaz.
- Uygulamanın içinden istendiğinde yedek alınamaz ve yedek geri yüklenemez.
- Uygulamanın aynı anda iki kez açılması engellenmez.
- Seans veya mola bitince ses veya bildirim gelmez.

## [0.4.0] - 2026-12-31

Seanslar artık bir göreve bağlanabiliyor. Hazır süreler ve mola geldi.

### Eklendi

- Görevler ekranı: görev ekleme, düzenleme, silme, tamamlama ve geri alma
- Tamamlanan görev büyüklüğüne göre XP verir: küçük 10, orta 25, büyük 60. Geri alınınca XP de geri alınır, yeniden tamamlamak ikinci kez XP vermez. Tamamlanmış görevi silmek XP'sini silmez.
- Seanstan önce isteğe bağlı görev seçimi. Seans sürerken görevin adı görünür, özette tek tıkla tamamlanır.
- Geçmiş, seansın hangi görev için yapıldığını yazar
- Hazır süreler: 25, 50 ve 90 dakika. "Özel" ile 1 ile 180 dakika arası yazılır.
- Seanstan sonra mola: çalışılan süre 50 dakikadan azsa 5, 90 dakikadan azsa 10, daha fazlaysa 15 dakika. Mola kaydedilmez ve XP vermez.
- Geniş panonun sol üstünde bugünkü odak süresi ve biten görev sayısı

### Düzeltildi

- Erken bitirilen seans kaydedilemediğinde ekran "Odak" yazmaya devam ediyordu, artık "Kaydedilemedi" yazar
- Ekran okuyucular geçmişteki satırları anlamsız bir adla okuyordu, artık süreyi, tarihi ve sonucu okur

### Önceki sürümden geçiş

- Seanslar, XP ve seri yerinde kalır, eski seanslar görevsiz görünür. Dosya güncellendikten sonra v0.3.0 ile açılamaz.

### Bilinen sınırlar

- Geçmişteki seanslar silinemez ve düzeltilemez, görevleri sonradan değiştirilemez.
- Seçilen süre ve görev, uygulama kapanınca hatırlanmaz.
- Uygulamanın içinde yedek alma yoktur.
- Uygulamanın aynı anda iki kez açılması engellenmez.
- Seans veya mola bitince ses veya bildirim gelmez.

## [0.3.0] - 2026-12-31

Seanslar artık XP, seviye ve seri kazandırıyor. Dar pencere geniş bir panoya dönüştü.

### Eklendi

- Çalışılan her tam dakika 3 XP verir. 10 dakikadan kısa çalışma XP vermez, duraklamalar sayılmaz. Erken bitirilen seans da dakikası kadar XP verir.
- Seviye: N. seviyeye ulaşmak için toplam 25 x N x (N - 1) XP gerekir
- Seri: üst üste çalışılan günler. Günün XP veren ilk seansı ayrıca 10 XP getirir. Pazartesiden pazara her haftanın ilk kaçan günü dinlenme günüdür, seriyi bozmaz.
- Seans sonu özeti: çalışılan süre, kazanılan XP ve nereden geldiği, varsa yeni seviye ve sıradaki adım
- Geniş pano: ortada parıltılı halka, sağ üstte seviye ve seri, altta gezinme çubuğu. 840 birimden dar pencerede tek sütun görünür.
- Seans sürerken halka, süre ve düğmeler dışındaki her şey solar. Windows'ta animasyon efektleri kapalıysa hareketler atlanır.

### Değişti

- Pencere 1120 x 720 açılır, en küçük boyutu yine 320 x 470'tir
- Kaydedilemeyen seans ekranda kalır ve "Bitir" ile yeniden denenir. Önceden "Yeni seans" düğmesi çıkıyordu ve basılınca o seansın bitişi kaydedilmiyordu.

### Önceki sürümden geçiş

- v0.2.0 ile kaydedilen seanslar yerinde kalır ve ilk açılışta XP'lerini bir kez alır. Dosya güncellendikten sonra v0.2.0 ile açılamaz.

### Bilinen sınırlar

- Geçmişteki seanslar silinemez ve düzeltilemez.
- Uygulamanın içinde yedek alma yoktur.
- Uygulamanın aynı anda iki kez açılması engellenmez.
- Seans bitince ses veya bildirim gelmez.

## [0.2.0] - 2026-12-30

Seanslar artık kaydediliyor.

### Eklendi

- Seanslar bilgisayardaki bir SQLite veritabanına kaydedilir
- Süren veya duraklatılmış seans, uygulama zorla kapatılsa bile açılışta geri gelir
- "Geçmiş" sekmesi: biten seansların başlangıcı, çalışılan süresi ve sonucu
- Kayıt dosyası okunamazsa nedeni ve dosyanın yerini söyleyen mesaj

### Nasıl davranır

- Uygulama kapalıyken süren seansın süresi akmaya devam eder. Süre o arada dolarsa seans tamamlanmış sayılır.
- Erken bitirilen seans, çalışılan süreyle geçmişe girer. 1 dakikadan kısa çalışılan seans girmez.

### Bilinen sınırlar

- Geçmişteki seanslar silinemez ve düzeltilemez.
- Uygulamanın içinde yedek alma yoktur.
- Uygulamanın aynı anda iki kez açılması engellenmez.
- Seans bitince ses veya bildirim gelmez.

## [0.1.0] - 2026-12-30

İlk sürüm: çalışan bir odak sayacı.

### Eklendi

- 1 ile 180 dakika arasında süre seçme (başlangıçta 25)
- Seansı başlatma, duraklatma, sürdürme ve bitirme
- Kalan süre ve geçen süre kadar dolan ilerleme halkası
- Koyu arayüz ve pencere küçülünce orantılı küçülen kart
- .NET kurmadan açılan tek dosyalık `.exe`

### Bilinen sınırlar

- Seanslar kaydedilmez, uygulama kapanınca süren seans kaybolur.
- Seans bitince ses veya bildirim gelmez.

[0.2.0]: https://github.com/MuhammetTahaKose/myStats/releases/tag/v0.2.0
[0.1.0]: https://github.com/MuhammetTahaKose/myStats/releases/tag/v0.1.0
