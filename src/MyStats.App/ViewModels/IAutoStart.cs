namespace MyStats.App;

/// <summary>Windows açılınca uygulamanın da başlaması. Testler bilgisayarın ayarını değiştirmesin diye sahtesini verir.</summary>
public interface IAutoStart
{
    bool IsEnabled { get; }

    void Set(bool isEnabled);
}
