namespace MyStats.Data;

/// <summary>Dosyayı daha yeni bir uygulama sürümü oluşturmuş, bu sürüm onu okumayı bilmiyor.</summary>
public class DatabaseTooNewException(int databaseVersion, int knownVersion) : Exception(
    "Veritabanı, uygulamanın daha yeni bir sürümüyle oluşturulmuş. " +
    $"Dosyanın yapısı {databaseVersion}. sürümde, bu uygulama en fazla {knownVersion}. sürümü tanıyor.");
