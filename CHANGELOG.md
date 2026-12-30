# Değişiklik günlüğü

Sürüm numaraları [Semantic Versioning](https://semver.org/lang/tr/) kuralına uyar: `BÜYÜK.KÜÇÜK.YAMA`.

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

[0.1.0]: https://github.com/MuhammetTahaKose/myStats/releases/tag/v0.1.0
