using Microsoft.Data.Sqlite;

namespace MyStats.App;

/// <summary>Kaydetme hatasını yakalar ve kullanıcıya söyler, uygulama kapanmaz.</summary>
/// <param name="showError">
/// Mesajı gösteren metot. Uygulama burada pencere açar, testler ise yalnızca metni saklar.
/// </param>
public class SaveGuard(Action<string> showError)
{
    /// <summary>Kaydetme işini çalıştırır. Kaydedilemezse false döner.</summary>
    public bool Try(Action save)
    {
        try
        {
            save();
            return true;
        }
        catch (SqliteException error)
        {
            showError(
                "Son işlem kaydedilemedi. Uygulamayı şimdi kapatırsanız bu işlem kaybolur.\n\n" +
                $"Neden: {error.Message}");
            return false;
        }
    }
}
