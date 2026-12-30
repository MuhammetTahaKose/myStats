# Öğrendiklerim

Her sürümde geçen kavramların kısa özeti. Her kavram için: hangi sorunu çözüyor, projede nerede.

## v0.1.0: Sayaç

### Proje yapısı

**SDK ve `global.json`:** SDK, kodu derleyen araç takımıdır. Bilgisayarda birden fazla .NET sürümü olabilir. `global.json` projenin .NET 10 ile derlenmesini sağlar.

**Solution ve proje:** Proje (`.csproj`) tek başına derlenen bir parçadır, solution (`MyStats.slnx`) projeleri bir arada tutar. Kurallar `MyStats.Domain`, ekran `MyStats.App` projesindedir. Ekran kuralları kullanır, kurallar ekranı tanımaz. Bu yüzden kurallar pencere açmadan test edilir.

### C# ve test

**Kapsülleme (encapsulation):** Bir nesnenin verisinin dışarıdan bozulmasını önler. `FocusSession` alanları `private` olduğu için süre yalnızca `Pause` ve `Resume` gibi metotlarla değişir.

**Zaman damgası (timestamp):** Her saniye bir sayıyı azaltmak, bilgisayar yavaşlayınca hata biriktirir. `FocusSession` bunun yerine kalan süreyi hesaplar:

```
çalışılan = şimdi - başlangıç - duraklamalar
kalan     = süre - çalışılan
```

**Birim testi (unit test):** Kodun küçük bir parçasını otomatik dener. Şu anki zaman `FocusSession` metotlarına dışarıdan verilir. Test böylece 25 dakika beklemez, "25 dakika sonrasını" parametre olarak gönderir.

### Ekran

**XAML:** Ekranın görünümünü C# kodundan ayrı tanımlar. Görünüm `MainWindow.xaml`, davranış `MainWindow.xaml.cs` dosyasındadır.

**Olay (event):** Program düğmeye ne zaman basılacağını bilemez. "Basılınca şu metodu çağır" denir: `Click="StartButton_Click"`.

**`DispatcherTimer`:** Belirli aralıklarla olay üretir. Ekranı saniyede 5 kez yeniler, süreyi saymaz.

**Stil (style):** Renkler `Colors.xaml`, düğme görünümleri `Controls.xaml` dosyasındadır. Bir stil başka bir stili temel alabilir, bu nesne yönelimli programlamadaki kalıtıma (inheritance) benzer.

### Git ve yayın

**Dal (branch) ve birleştirme (merge):** Yarım kalan iş `main` dalını bozmasın diye her issue kendi dalında yapılır, bitince `main` ile birleştirilir.

**Semantic versioning:** Sürüm numarası değişikliğin büyüklüğünü anlatır. Hata düzeltmesi `0.1.1`, yeni özellik `0.2.0` olur. 1.0.0 öncesi "henüz deneme" demektir. Numara `Directory.Build.props` dosyasında tek yerde durur.

**Etiket (tag):** Bir commit'e verilen kalıcı ad. Dal yeni commit'lerle ilerler, etiket yerinde kalır. `v0.1.0` kodunun hangisi olduğu böylece hep bellidir.

**Release derlemesi:** Debug derlemesi hata ayıklamak içindir, Release derlemesi kullanmak için iyileştirilir.

**Self-contained yayın:** .NET, `.exe` dosyasının içine konur. Dosya büyür, ama kullanıcının ayrıca .NET kurması gerekmez.

## v0.2.0: Kayıt

### Seansın kuralları

**Durum (state):** Bir nesnenin o anki değerlerinin tümü. Seans çalışıyor, duraklatılmış veya bitmiş olabilir. `FocusSession`, aynı anda hem duraklatılmış hem bitmiş olmasına izin vermez. Hep doğru kalan böyle kurallara **invariant** denir.

**Factory method:** Nesneyi constructor yerine adı olan bir metotla kurmak. `new FocusSession(...)` yeni seans başlatır, `FocusSession.Restore(...)` kayıtlı seansı geri kurar. Restore anlamsız değer gelirse nesneyi oluşturmaz.

### Veritabanı

**Şema (schema):** Tabloların ve sütunların tanımı. `focus_sessions` tablosunda her satır bir seanstır. `CHECK` gibi kısıtlar (constraint) hatalı satırı veritabanının kendisinin reddetmesini sağlar.

**UUID:** Rastgele üretilen, pratikte çakışmayan kimlik. 1, 2, 3 diye artan numara iki cihazda aynı değeri üretebilir. UUID ileride Windows ve Android kayıtlarını birleştirmeyi kolaylaştırır.

**Migration:** Veritabanının yapısını değiştiren numaralı SQL dosyası. Kullanıcının bilgisayarında eski yapıda bir dosya olabilir. Uygulama açılışta yalnızca eksik numaraları çalıştırır, var olan veri kalır. İlk dosya `001_create_focus_sessions.sql`.

**Transaction:** Birden çok değişikliği tek parça yapar: ya hepsi yazılır ya hiçbiri. Tablo oluşup numarası yazılmadan elektrik kesilirse ikisi de geri alınır (rollback).

**Parametreli SQL:** Değerler SQL metnine eklenmez, `$id` gibi parametrelerle ayrı gönderilir. Böylece bir değerin içindeki yazı komut gibi çalışamaz. Bu açığın adı SQL injection.

**Soft delete:** Satırı silmek yerine `deleted_at` sütununu doldurmak. 1 dakikadan kısa seanslar böyle işaretlenir ve geçmişte görünmez.

### Kodun düzeni

**Katmanlı mimari (layered architecture):** Her projenin tek bir işi vardır. `MyStats.Domain` kuralları, `MyStats.Data` SQL'i, `MyStats.App` ekranı bilir. Domain diğer ikisini tanımaz.

**Repository:** Bir tablonun SQL'ini tek sınıfta toplar. Ekran `repository.Add(session, now)` der, tablonun sütunlarını bilmez.

**Dependency injection:** Nesne ihtiyacı olanı kendisi oluşturmaz, dışarıdan alır. `MainWindow`, repository'yi constructor parametresi olarak alır ve veritabanının yerini bilmez.

**Entegrasyon testi (integration test):** Birim testi tek sınıfı dener, entegrasyon testi parçaları birlikte dener. `MyStats.Data.Tests` gerçek bir SQLite dosyasına yazar ve geri okur.

### Uygulama ve ekran

**Yaşam döngüsü (application lifecycle):** Uygulamanın açılma, çalışma ve kapanma aşamaları. Zorla kapatılan uygulamada kapanış kodu çalışmaz. Bu yüzden seans kapanışta değil, her düğmeye basıldığında kaydedilir.

**Veri bağlama (data binding):** Ekran, göstereceği değeri nesneden kendisi okur: `{Binding WorkedText}`. Liste bir `ObservableCollection` olduğu için yeni seans eklenince ekrana haber verir ve satır kendiliğinden belirir.

### Yayın

**Yerel kütüphane (native library):** SQLite C ile yazılmıştır, işlemcinin doğrudan çalıştırdığı bir `.dll` dosyasıdır (`e_sqlite3.dll`). Windows onu diskten yükler. Tek dosyalık `.exe` onu içinde taşır ve açılırken geçici klasöre çıkarır. `MyStats.App.csproj` içindeki `IncludeNativeLibrariesForSelfExtract` ayarı bunu sağlar.

**Uygulama ile veriyi ayırma:** Veri `.exe` dosyasının yanında değil, `%LOCALAPPDATA%\myStats` klasöründedir. Yeni sürüm başka bir klasöre indirilse de aynı kayıtları açar.

## v0.3.0: XP

### Kurallar

**Saf fonksiyon (pure function):** Aynı girdiye hep aynı sonucu verir, saat okumaz, veritabanına yazmaz. `XpRules.GetFocusXp` 25 dakika için her zaman 75 döner. Bu yüzden test etmek için hiçbir hazırlık gerekmez.

**Test yazarak ilerleme (test-driven development, TDD):** Önce başarısız olan test, sonra onu geçiren kod yazılır. XP, seviye ve seri kuralları böyle yazıldı. Sınır değerleri ayrı denenir: 49 XP 1. seviye, 50 XP 2. seviye.

**Bilerek bozma (mutation testing):** Testlerin gerçekten bir şey denediğini gösterir. Koda bilerek hata konur, testler yine geçiyorsa eksik test vardır. Seri kuralında böyle bir eksik bulundu.

**An ile gün farkı:** Aynı an İstanbul'da 6 Ocak, New York'ta 5 Ocak olabilir. An (`DateTimeOffset`) UTC saklanır, gün (`DateOnly`) saat dilimiyle hesaplanır. `LocalDay` sınıfı bu işi yapar.

**Tek geçişli algoritma, O(n):** `Streak.FromWorkedDays` sıralı günlere bir kez bakar ve akılda yalnızca üç değer tutar. Dinlenme günü kuralı yüzünden bugünden geriye değil, baştan sona sayılır.

### Kayıt

**Yalnızca eklenen kayıt (append-only ledger):** `xp_events` tablosu bankadaki hesap hareketleri gibidir. Toplam bir yerde saklanmaz, `SUM` ile hesaplanır. Yanlış satır silinmez, eksi değerli satır eklenir.

**Tekrarlanabilir işlem (idempotency):** Aynı işlemi iki kez yapmak sonucu değiştirmez. `XpRepository.SetNet` "75 ekle" demez, "bu seansın net XP'si 75 olsun" der ve yalnızca eksik farkı yazar.

**İki tabloyu kapsayan transaction:** Seansın bitişi ve XP'si birlikte yazılır. Biri yazılamazsa diğeri de geri alınır, `SessionFinisher` bunu sağlar.

**`GROUP BY` ve `HAVING`:** Satırları gruplayıp toplar. `WHERE` satırları, `HAVING` toplandıktan sonra grupları eler. Çalışılan günler böyle bulunur.

### Ekran

**Duyarlı düzen (responsive layout):** Aynı içerik pencere boyutuna göre yerleşir. `MainWindow.ApplyLayout`, 840 birimin altında seviyeyi köşeden halkanın üstüne taşır.

**View model:** Ekranda görünecek değerleri hazır yazılar olarak tek nesnede toplar. XAML hesap yapmaz, `PlayerStatus` nesnesini okur.

**Değişmezlik (immutability):** `SessionSummary` bir `record`'dur, oluştuktan sonra değişmez. Ekran aynı sonucu güvenle yeniden çizer.

**Ekran durumu (UI state):** Ekran aynı anda tek durumdadır: hazır, çalışıyor, duraklatıldı veya özet. Sonlu durum makinesi (finite state machine) gibi düşünülebilir.

**Animasyon:** WPF bir özelliğin ara değerlerini kendisi hesaplar. Tek özellik için `BeginAnimation`, birlikte başlayan birkaç hareket için `Storyboard` kullanılır. Yalnızca dependency property türündeki özellikler canlandırılabilir.

### Yayın

**Geriye dönük uyumluluk (backward compatibility):** Yeni sürüm eski veriyi açabilmelidir. İkinci migration yalnızca yeni tablo ekler, eski seanslara dokunmaz. Eski sürüm yeni dosyayı açmayı reddeder, böylece bilmediği yapıyı bozmaz.
