using System.Globalization;
using System.Windows.Input;
using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>
/// Sayaç ekranının mantığı: seansı yönetir, kaydeder ve ekranda okunacak değerleri hazırlar (view model).
/// Pencereyi tanımaz, bu yüzden pencere açılmadan test edilir.
/// </summary>
/// <remarks>
/// Seans her değiştiğinde hemen kaydedilir, kapanış beklenmez: zorla kapatılan uygulamada kapanış kodu çalışmaz.
/// </remarks>
public class TimerViewModel : ObservableObject
{
    private const int DefaultMinutes = 25;
    private const int MinMinutes = 1;
    private const int MaxMinutes = 180;

    private readonly FocusSessionRepository _repository;
    private readonly SessionFinisher _finisher;
    private readonly PlayerProgress _progress;
    private readonly SaveGuard _guard;
    private readonly TimeProvider _clock;

    // Ekranın durumu bu iki alandan çıkar. İkisi de null ise ekran hazırdır, aynı anda ikisi birden dolu olmaz.
    private FocusSession? _session;
    private SessionSummary? _summary;

    private DateOnly _shownDay;

    /// <param name="clock">Saat. Testler buraya ileri alınabilen sahte bir saat verir.</param>
    public TimerViewModel(
        FocusSessionRepository repository,
        SessionFinisher finisher,
        PlayerProgress progress,
        SaveGuard guard,
        TimeProvider clock)
    {
        _repository = repository;
        _finisher = finisher;
        _progress = progress;
        _guard = guard;
        _clock = clock;

        StartCommand = new RelayCommand(Start);
        PauseCommand = new RelayCommand(Pause);
        ResumeCommand = new RelayCommand(Resume);
        EndCommand = new RelayCommand(End);
        NewSessionCommand = new RelayCommand(StartOver);

        // Önceki açılıştan yarım kalan seans, yoksa null.
        _session = repository.GetActive();
        _progress.PropertyChanged += (_, _) => ShowStatus();
        Status = CreateStatus();
        Update();
    }

    /// <summary>Seans bitip kaydedilince, geçmişe girecek kadar uzunsa haber verir. O anda Summary hazırdır.</summary>
    public event Action<FocusSession>? SessionFinished;

    public ICommand StartCommand { get; }

    public ICommand PauseCommand { get; }

    public ICommand ResumeCommand { get; }

    public ICommand EndCommand { get; }

    public ICommand NewSessionCommand { get; }

    public TimerState State
    {
        get;
        private set
        {
            if (Set(ref field, value))
            {
                Notify(nameof(IsReady));
                Notify(nameof(IsRunning));
                Notify(nameof(IsPaused));
                Notify(nameof(IsSummary));
                Notify(nameof(HasSession));
            }
        }
    }

    public bool IsReady => State == TimerState.Ready;

    public bool IsRunning => State == TimerState.Running;

    public bool IsPaused => State == TimerState.Paused;

    public bool IsSummary => State == TimerState.Summary;

    /// <summary>Bitirilebilecek bir seans var mı?</summary>
    public bool HasSession => State is TimerState.Running or TimerState.Paused or TimerState.SaveFailed;

    /// <summary>Halkanın ortasındaki büyük yazı: kalan süre, özette çalışılan süre.</summary>
    public string TimeText { get; private set => Set(ref field, value); } = "";

    public string StatusText { get; private set => Set(ref field, value); } = "";

    /// <summary>Halkanın dolu kısmı, 0 ile 1 arası.</summary>
    public double RingProgress { get; private set => Set(ref field, value); }

    /// <summary>Süre kutusundaki metin. Ekran bu özelliğe yazar, bu yüzden geçersiz bir metin de olabilir.</summary>
    public string MinutesText
    {
        get;
        set
        {
            if (Set(ref field, value))
            {
                ErrorText = "";
                Update();
            }
        }
    } = DefaultMinutes.ToString(CultureInfo.InvariantCulture);

    public string ErrorText { get; private set => Set(ref field, value); } = "";

    /// <summary>Seviye, seri ve sıradaki adımın yazıları.</summary>
    public PlayerStatus Status { get; private set => Set(ref field, value); }

    /// <summary>Biten seansın sonucu, özet gösterilmiyorsa null.</summary>
    public SessionSummary? Summary => _summary;

    private DateTimeOffset Now => _clock.GetUtcNow();

    private DateOnly Today => LocalDay.Of(Now, _clock.LocalTimeZone);

    /// <summary>
    /// Saniyede birkaç kez çağrılır. Süreyi saymaz, zaman damgasından yeniden okur.
    /// Süresi dolan seansı bitirir, uygulama kapalıyken dolduysa da.
    /// </summary>
    public void Tick()
    {
        // EndedAt dolunca koşul bir daha sağlanmaz, bu yüzden bitiş yalnızca bir kez yazılır.
        if (_session is { EndedAt: null } && _session.IsFinished(Now))
        {
            EndSession();
        }

        Update();
    }

    /// <summary>Uygulama gece yarısından sonra açık kaldıysa seriyi ve günü yeniler.</summary>
    public void CheckDay()
    {
        if (Today != _shownDay)
        {
            ShowStatus();
        }
    }

    private void Start()
    {
        if (!IsReady)
        {
            return;
        }

        if (!TryReadMinutes(out int minutes))
        {
            ErrorText = $"{MinMinutes} ile {MaxMinutes} arasında bir tam sayı yazın.";
            return;
        }

        DateTimeOffset now = Now;
        FocusSession session = new(TimeSpan.FromMinutes(minutes), now);

        // Kaydedilemeyen seans başlatılmaz.
        if (_guard.Try(() => _repository.Add(session, now)))
        {
            _session = session;
            Update();
        }
    }

    private void Pause()
    {
        ChangeSession((session, now) => session.Pause(now), _repository.Update);

        // Düğmeye tam süre dolarken basıldıysa seans duraklamaz, biter.
        Tick();
    }

    private void Resume()
    {
        ChangeSession((session, now) => session.Resume(now), _repository.Update);
        Tick();
    }

    private void End()
    {
        EndSession();
        Update();
    }

    private void StartOver()
    {
        _summary = null;
        ShowStatus();
        Update();
    }

    /// <summary>Seansı değiştirir ve son durumunu verilen yolla kaydeder. Kaydedilemezse false döner.</summary>
    private bool ChangeSession(
        Action<FocusSession, DateTimeOffset> change,
        Action<FocusSession, DateTimeOffset> save)
    {
        if (_session == null)
        {
            return false;
        }

        FocusSession session = _session;
        DateTimeOffset now = Now;
        change(session, now);

        return _guard.Try(() => save(session, now));
    }

    /// <summary>
    /// Seansı bitirir, XP'siyle birlikte kaydeder ve özetini hazırlar.
    /// Kaydedilemezse seans ekranda kalır, Bitir düğmesine yeniden basılabilir.
    /// </summary>
    private void EndSession()
    {
        int totalXpBefore = _progress.Xp.TotalXp;

        if (_session == null || !ChangeSession((session, now) => session.End(now), FinishAndReadXp))
        {
            return;
        }

        FocusSession finished = _session;
        _session = null;

        // 1 dakikadan kısa çalışılan seans geçmişe girmez ve özet göstermez, ekran başa döner.
        if (finished.BelongsInHistory)
        {
            _summary = SessionSummary.Create(finished, totalXpBefore, _progress.Xp.TotalXp);
        }

        ShowStatus();
        Update();

        if (_summary != null)
        {
            SessionFinished?.Invoke(finished);
        }
    }

    // Okuma hata verirse seans bitmemiş gibi ekranda kalır ve düğmeye yeniden basılabilir.
    // Finish tekrarlanınca ikinci kez XP yazmaz.
    private void FinishAndReadXp(FocusSession session, DateTimeOffset now)
    {
        _finisher.Finish(session, now);
        _progress.Reload();
    }

    /// <summary>Durumu ve yazıları seansın o anki haline göre yeniden hesaplar.</summary>
    private void Update()
    {
        DateTimeOffset now = Now;
        State = GetState(now);

        StatusText = State switch
        {
            TimerState.Running => "Odak",
            TimerState.Paused => "Duraklatıldı",
            TimerState.SaveFailed => "Kaydedilemedi",
            TimerState.Summary => _summary!.IsCompleted ? "Tamamlandı" : "Erken bitti",
            _ => "",
        };

        if (_summary != null)
        {
            TimeText = DurationText.Format(_summary.Worked);
            RingProgress = 1;
        }
        else if (_session != null)
        {
            TimeText = FormatTime(_session.GetRemaining(now));
            RingProgress = _session.GetProgress(now);
        }
        else
        {
            TimeText = TryReadMinutes(out int minutes) ? FormatTime(TimeSpan.FromMinutes(minutes)) : "--:--";
            RingProgress = 0;
        }
    }

    private TimerState GetState(DateTimeOffset now)
    {
        if (_summary != null)
        {
            return TimerState.Summary;
        }

        if (_session == null)
        {
            return TimerState.Ready;
        }

        // Biten seans kaydedilince _session null olur. Hâlâ buradaysa kaydedilememiştir.
        if (_session.EndedAt != null)
        {
            return TimerState.SaveFailed;
        }

        return _session.IsPaused ? TimerState.Paused : TimerState.Running;
    }

    private void ShowStatus() => Status = CreateStatus();

    private PlayerStatus CreateStatus()
    {
        _shownDay = Today;

        return new PlayerStatus(_progress.Xp, _shownDay, _summary);
    }

    private bool TryReadMinutes(out int minutes)
    {
        // NumberStyles.None yalnızca rakam kabul eder: "-5" ve "2,5" geçersizdir.
        bool isNumber = int.TryParse(
            MinutesText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out minutes);

        return isNumber && minutes >= MinMinutes && minutes <= MaxMinutes;
    }

    private static string FormatTime(TimeSpan time)
    {
        // Yukarı yuvarlanır: seans 25:00'dan başlar, 00:00 ancak süre gerçekten bitince görünür.
        int totalSeconds = (int)Math.Ceiling(time.TotalSeconds);

        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }
}
