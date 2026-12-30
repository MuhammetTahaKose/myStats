# Değişiklik günlüğü

Sürüm numaraları [Semantic Versioning](https://semver.org/lang/tr/) kuralına uyar: `BÜYÜK.KÜÇÜK.YAMA`.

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
