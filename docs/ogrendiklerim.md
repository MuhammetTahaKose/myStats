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

## v0.4.0: Görevler

### Ekran mantığını ayırma

**MVVM (Model, View, ViewModel):** Model veriyi ve kuralları tutar (`FocusSession`, `UserTask`). View ekranı çizer (`MainWindow.xaml`). ViewModel ikisinin arasındadır (`TimerViewModel`): ne gösterileceğine karar verir ama pencereyi tanımaz. Bu yüzden ekranın davranışı pencere açılmadan test edilir.

**`INotifyPropertyChanged`:** Özellik değişince ekrana haber veren arayüz (interface). Observer deseninin (pattern) WPF'teki halidir. `ObservableObject` bunu tek yerde yapar. Listeler için aynı işi `ObservableCollection` görür.

**`ICommand`:** Düğmenin yapacağı işi nesne olarak taşır. XAML metodun adını değil, `RelayCommand` nesnesini bilir.

**İki yönlü bağlama (two-way binding):** Ekran özelliği gösterir, kullanıcı değiştirince özelliğe yazar. Süre seçenekleri ve görev adı kutusu böyle çalışır.

**Bağımlılığı dışarıdan verme (dependency injection):** `TimerViewModel` saati kendisi okumaz, `TimeProvider` alır. Uygulama gerçek saati, test elle ilerletilen sahte saati verir. Mesaj kutuları da `IDialogs` arayüzüyle aynı şekilde ayrıldı.

**Yeniden düzenleme (refactoring):** Davranışı değiştirmeden kodu düzenlemek. MVVM'e geçiş yeni özelliklerden önce, ayrı bir issue'da yapıldı. Böylece bir şey bozulsaydı nedeni belli olurdu.

### Veri

**Yabancı anahtar (foreign key):** `focus_sessions.task_id`, `tasks` tablosundaki bir satırı gösterir. Veritabanı, var olmayan bir görevin yazılmasına izin vermez.

**`LEFT JOIN`:** Soldaki tablonun her satırını getirir, sağda karşılığı yoksa `NULL` yazar. `JOIN` kullanılsaydı görevsiz seanslar geçmişten kaybolurdu.

**Var olan tabloya sütun ekleme:** Üçüncü migration `ALTER TABLE ... ADD COLUMN` kullanır. Eski satırlarda yeni sütun `NULL` olur, bu da "görevsiz" demektir.

**Yumuşak silme (soft delete):** Silinen görevin satırı kalır, `deleted_at` dolar. Geçmişteki seans, görevin adını bu sayede hâlâ okur.

**Dengeleyici kayıt (compensating entry):** Geri alınan görevin XP satırı silinmez, eksi değerli satır eklenir. Ödül hangi güne yazıldıysa o günden düşülür.

**Türetilmiş değer (derived state):** Bugünün toplamları saklanmaz, kayıtlardan hesaplanır. Aynı bilgiyi iki yerde tutmamak, veritabanı dersindeki normalizasyonun da amacıdır.

**Yarı açık aralık (half-open interval):** Gün, başlangıcı dahil, ertesi günün başlangıcı hariç alınır. Hiçbir an iki güne birden düşmez.

### Test ve hata ayıklama

**Tek doğruluk kaynağı (single source of truth):** Onay kutusu kendi işaretini tuttuğu için kaydedilmeyen görev tamamlanmış görünebiliyordu. İşaret artık yalnızca kayıttaki durumdan geliyor.

**Duman testi (smoke test):** XAML'da yanlış yazılan kaynak adı derlemede değil, pencere açılırken hata verir. `MainWindowTests` pencereyi ve bütün ekranları kurarak bunu yakalar.

**Hata mesajını okuma:** `XamlParseException` yalnızca nerede olduğunu söyler. Asıl neden `Inner Exception` satırındadır: "'ThinScrollBar' adlı kaynak bulunamıyor".

**Sınır değer testi (boundary testing):** Mola uzunluğu 49,99, 50, 89,99 ve 90 dakika için ayrı ayrı denenir. Hatalar en çok eşiğin tam üstünde ve hemen altında çıkar.

## v0.5.0: İstatistik

### Hesap

**Gruplama:** SQL'deki `GROUP BY` ile C#'taki LINQ `GroupBy` aynı işi yapar: aynı anahtarı taşıyan satırları bir araya getirir. Günlere bölme burada C#'ta yapıldı, çünkü SQLite saat dilimlerini tanımaz.

**Yaz saati geçişi (daylight saving time):** Yerel saat ileri alınınca bir saat atlar ama geçen süre atlamaz. Bu yüzden süre UTC anlardan hesaplanır, yerel saat yalnızca "hangi saate yazılacak" sorusu için sorulur.

**Bölüştürme:** 09:50 ile 10:15 arasındaki seans saat 9'a 10, saat 10'a 15 dakika yazar. Tamamı başladığı saate yazılsaydı uzun seanslar sonucu bozardı.

**Kademelere ayırma (binning):** Isı haritası süreyi beş renge indirir. Eşikler sabittir, böylece aynı renk her hafta aynı anlama gelir.

### Veritabanı

**Index:** Kitabın arkasındaki dizin gibidir. `started_at` sıralı tutulduğu için SQLite bütün tabloyu okumaz, aralığın başını bulup oradan ilerler. Veri yapılarındaki B-tree budur. `EXPLAIN QUERY PLAN` sorgunun index kullanıp kullanmadığını söyler.

**Güncellemeden önce yedek:** Migration dosyayı değiştirir. Kopya önce geçici bir adla yazılır, tamamlanınca adı değiştirilir (atomic rename). Yarım kalan kopya bu sayede hiçbir zaman gerçek yedek gibi görünmez.

### Ekran

**Ölçekleme (scaling):** En uzun çubuk 1 sayılır, diğerleri ona bölünür. Sonuç, çubuğun ekrandaki uzunluğuyla çarpılır. `ScaleConverter` bunu yapar.

**`ItemsControl` ve kalıp (template):** Liste verilir, her öğe için aynı kalıp çizilir. Çubuk grafik de ısı haritası da böyle çizildi, grafik paketi kullanılmadı.

**`UniformGrid` ve sıra numarası:** Izgara satır satır dolar. Haftaların sütun olması için gün sırası `gün x 26 + hafta` olarak dizilir. İki boyutlu dizinin tek boyutlu belleğe serilmesiyle aynı hesaptır.

## v0.6.0: Windows

### Süreçler

**Mutex:** Aynı anda tek sahibi olabilen kilit. Adlı olanı işletim sisteminde durur, bu yüzden iki ayrı program aynı kilidi görebilir. Uygulama açılırken "ilk ben miyim" sorusunu bununla sorar.

**Süreçler arası haberleşme (inter-process communication):** İkinci açılış, adlı bir olayla (`EventWaitHandle`) ilkine "pencereni göster" der ve kapanır.

### Windows ile konuşmak

**P/Invoke:** C#'tan Windows'un C ile yazılmış işlevlerini çağırmak. `NativeMethods` sınıfında yalnızca imzaları durur, kodu `user32.dll` içindedir.

**Mesaj döngüsü (message loop):** Windows her pencereye bir kuyruktan ileti gönderir: tuşa basıldı, kapan, kısayol geldi. Program bunları sırayla okur. Veri yapılarındaki kuyruğun (queue) ta kendisidir.

**Bit bayrakları (bit flags):** Pencerenin stili tek bir sayıdır, her biti bir özelliktir. `stil | NoActivate | ToolWindow` iki biti birden açar.

### C#

**`IDisposable`:** Çöp toplayıcı (garbage collector) belleği geri alır, Windows'a ait kaynakları almaz. Tepsi simgesi, kısayol ve mutex `Dispose` ile geri verilir.

**Olay (event) ile katman ayırma:** Sayaç "süre doldu" der, bildirimi kimin göstereceğini bilmez. Gözlemci (observer) kalıbıdır. Bu yüzden bildirim anları Windows olmadan test edilir.

**Uygulamanın yaşam döngüsü (lifecycle):** `OnStartup` açılış, `Closing` pencere kapanırken, `OnSessionEnding` Windows kapanırken, `OnExit` en son çalışır.

## v1.0.0: Kararlı

### Ayarlar

**Anahtar-değer tablosu ve upsert:** Her ayar bir satırdır, yeni ayar eklemek tabloyu değiştirmez. `INSERT ... ON CONFLICT DO UPDATE`, satır yoksa ekler, varsa günceller. Bedeli: veritabanı değerin türünü denetleyemez, denetimi kod yapar.

**Tek doğruluk kaynağı (single source of truth):** Ayar yalnızca `SettingsStore` içinde durur, ekranlar onu dinler. "Windows ile başla" seçeneği ise veritabanında hiç durmaz, çünkü doğrusunu Windows'un kendi listesi bilir. Veritabanındaki normalizasyonla aynı fikir: bir bilgi bir yerde.

**Kayıt defteri (registry):** Windows'un ayarları tuttuğu ağaç. `HKEY_CURRENT_USER` yalnızca o kullanıcınındır, bu yüzden yönetici izni istemez.

### Yedek

**Atomik değişim (atomic swap):** Yedek önce yandaki bir kopyada denetlenir ve güncellenir. Asıl dosya ancak en sonda, tek bir ad değiştirme işlemiyle yenisi olur. Öncesinde ne ters giderse gitsin eski kayıtlar durur. Transaction'ın dosyalardaki karşılığıdır.

**Dışarıdan gelen veriye güvenmemek (validation):** Seçilen dosya bozuk, başka bir programın veya daha yeni bir sürümün olabilir. `PRAGMA integrity_check` dosyanın sağlamlığına, `user_version` sürümüne bakar. Sonra uygulamanın okuyacağı her şey bir kez okunur.

**Hata yolunu test etmek:** Testlerin çoğu başarıyı değil yarıda kalmayı dener: yedek yazılamıyor, güncelleme hata veriyor, dosya kilitli. Veri kaybı bu yollarda olur.

### Erişilebilirlik

**Kontrast oranı:** Yazı ile zeminin parlaklık oranı, WCAG ölçütüne göre en az 4,5 olmalıdır. `ContrastTests` bunu hesaplar, renk değişirse uyarır.

**Klavye:** `Focusable` öğenin odak alabileceğini, `IsTabStop` Tab tuşunun orada duracağını, `TabIndex` sırayı söyler.

### Yayın

**Paketleme (packaging) ve kullanıcıya özel kurulum (per-user install):** Program `Program Files` yerine kullanıcının klasörüne yazılır, yönetici izni gerekmez. Kurulumu Inno Setup üretir, tarifi `installer/myStats.iss` dosyasındadır.

**Karma (hash) denetimi:** Betik, indirdiği aracın SHA-256 değerini beklenenle karşılaştırır. Bir bit bile farklıysa çalıştırmaz.

**Anlamsal sürümleme (semantic versioning):** `BÜYÜK.KÜÇÜK.YAMA`. 1.0.0 "hiç hata yok" değil, "bundan sonra uyumu bozan değişiklik BÜYÜK sayıyı artırır" sözüdür. Bu uygulamada söz, eski kayıtların her yeni sürümde açılmasıdır.

## v1.1.0: Gün seçme

### Arayüz

**Ortak stil (implicit style):** Adı (`x:Key`) olmayan stil, o türdeki her öğeye kendiliğinden uygulanır. İpuçlarının hepsi böyle tek yerden koyu oldu, sonradan eklenen ipucu da ek ayar istemez.

**Kalıp ve tetikleyici (`ControlTemplate`, trigger):** Kalıp, öğenin nasıl çizileceğini söyler. Trigger, bir koşul doğruyken kalıptaki bir parçayı değiştirir: gün seçilince nokta görünür. Birden çok trigger aynı özelliği değiştirirse sonda yazılan kazanır.

**Yerleşimi oynatmayan öğe:** `Canvas` içindeki tuş yer kaplamaz, `Hidden` görünmez ama yerini korur, `Collapsed` yerini de bırakır. Tuş çıkınca harita kaysaydı aynı kareye ikinci tıklama ıskalardı.

### Durum

**Seçim durumu (selection state):** Seçili gün yalnızca `StatisticsViewModel.SelectedDay` içinde durur. Harita, grafik ve kartlar onu dinler, kendi kopyasını saklamaz. Gözlemci (observer) kalıbı ile tek doğruluk kaynağının birlikte kullanılmasıdır.

### Hesap

**Tarihi ızgara konumuna çevirme:** İlk pazartesiden beri geçen günün 7'ye bölümü haftanın sütununu, kalanı satırını verir. Ay adları doğru sütuna böyle yerleşir.

**Aynı hesap, farklı aralık:** Gün, hafta ve son 4 hafta aynı `PeriodStatistics` hesabını kullanır, yalnızca başlangıç ve bitiş günü değişir. SQL'de sorguyu kopyalamak yerine parametre vermekle aynı fikirdir.

### Renk

**Yazı dışındaki işaretlerde kontrast:** Yazı için WCAG ölçütü 4,5, nokta gibi işaretler için 3'tür. Tek renkli nokta haritanın beş tonunda birden görünmez, bu yüzden koyu karede beyaz, açık karede koyudur. Test beş tonu da denetler.

### Yayın

**Küçük sürüm (minor release):** Uyumu bozmadan özellik eklenince ortadaki sayı artar: 1.0.0'dan 1.1.0'a. Kayıt dosyasının yapısı değişmedi.
