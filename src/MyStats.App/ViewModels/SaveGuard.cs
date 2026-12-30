using Microsoft.Data.Sqlite;

namespace MyStats.App;

/// <summary>Kaydetme hatasını yakalar ve kullanıcıya söyler, uygulama kapanmaz.</summary>
public class SaveGuard(IDialogs dialogs)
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
            dialogs.ShowError(
                "Son işlem kaydedilemedi. Uygulamayı şimdi kapatırsanız bu işlem kaybolur.\n\n" +
                $"Neden: {error.Message}");
            return false;
        }
    }
}
