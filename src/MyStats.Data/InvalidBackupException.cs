namespace MyStats.Data;

/// <summary>Seçilen dosya geri yüklenebilecek bir myStats yedeği değil. Şimdiki kayıtlara dokunulmamıştır.</summary>
public class InvalidBackupException(string message, Exception? cause = null) : Exception(message, cause);
