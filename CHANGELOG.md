# Değişiklik günlüğü

Sürüm numaraları [Semantic Versioning](https://semver.org/lang/tr/) kuralına uyar: `BÜYÜK.KÜÇÜK.YAMA`.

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
