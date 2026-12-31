namespace MyStats.App;

/// <summary>
/// Uygulamanın aynı anda bir kez açık olmasını sağlar. İkinci açılış, ilkinden penceresini göstermesini ister.
/// </summary>
/// <remarks>
/// İki nesne de adıyla bulunur ve işletim sisteminde durur, bu yüzden ayrı süreçler (process) onları paylaşır.
/// Uygulama zorla kapatılsa da Windows onları kaldırır, sonraki açılış engellenmez.
/// </remarks>
public sealed class SingleInstance : IDisposable
{
    private readonly EventWaitHandle _showRequest;
    private readonly Mutex _mutex;
    private RegisteredWaitHandle? _wait;

    public SingleInstance(string name)
    {
        // Sıra önemli: mutex varsa olay da vardır, ikinci açılışın isteği kaybolmaz.
        _showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{name}-show");
        _mutex = new Mutex(false, $@"Local\{name}", out bool isFirst);
        IsFirst = isFirst;
    }

    public bool IsFirst { get; }

    /// <summary>İlk açılan uygulamadan penceresini öne getirmesini ister.</summary>
    public void AskFirstToShow()
    {
        // Windows, arkadaki programın kendini öne getirmesini engeller. Öndeki program olarak izni biz veririz.
        NativeMethods.AllowSetForegroundWindow(NativeMethods.AnyProcess);
        _showRequest.Set();
    }

    /// <param name="show">Uygulama yeniden açılmak istenince çalışır. Arayüzün iş parçacığında (thread) çağrılmaz.</param>
    public void WhenAskedToShow(Action show) =>
        _wait = ThreadPool.RegisterWaitForSingleObject(
            _showRequest, (_, _) => show(), null, Timeout.Infinite, executeOnlyOnce: false);

    public void Dispose()
    {
        _wait?.Unregister(null);
        _mutex.Dispose();
        _showRequest.Dispose();
    }
}
