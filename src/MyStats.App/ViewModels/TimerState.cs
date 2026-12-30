namespace MyStats.App;

/// <summary>Sayaç ekranının durumu. Ekran aynı anda yalnızca birindedir.</summary>
public enum TimerState
{
    /// <summary>Yeni seans başlatılabilir.</summary>
    Ready,

    Running,

    Paused,

    /// <summary>Seans bitti ama kaydedilemedi. Bitir düğmesi yeniden dener.</summary>
    SaveFailed,

    /// <summary>Biten seansın özeti gösteriliyor.</summary>
    Summary,

    /// <summary>Mola sürüyor.</summary>
    Break,
}
