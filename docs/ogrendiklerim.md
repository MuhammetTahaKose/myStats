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
