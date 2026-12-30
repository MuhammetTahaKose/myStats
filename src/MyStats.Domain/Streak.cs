namespace MyStats.Domain;

/// <summary>
/// Üst üste çalışılan günlerin sayısı. Saklanmaz, çalışılan günlerden hesaplanır.
/// </summary>
/// <remarks>
/// Pazartesiden pazara her haftanın bir dinlenme hakkı vardır: ilk kaçan gün seriyi korur
/// ama sayıyı artırmaz, aynı hafta ikinci kaçan gün seriyi bitirir.
/// </remarks>
/// <param name="Days">Serideki çalışılan gün sayısı, dinlenme günleri sayılmaz.</param>
/// <param name="IsRestDayUsed">Bugünün haftasında dinlenme hakkı kullanıldı mı?</param>
public record Streak(int Days, bool IsRestDayUsed)
{
    /// <param name="workedDays">En az bir seansın XP verdiği yerel günler. Sırası ve tekrarı önemsizdir.</param>
    /// <param name="today">Kullanıcının yerel günü. Çalışılmadıysa bile henüz kaçmış sayılmaz.</param>
    public static Streak FromWorkedDays(IEnumerable<DateOnly> workedDays, DateOnly today)
    {
        int count = 0;
        DateOnly nextDay = default;      // seride sırası gelen gün
        DateOnly? restDayWeek = null;    // hakkın en son kullanıldığı haftanın pazartesisi

        foreach (DateOnly day in workedDays.Where(day => day <= today).Distinct().Order())
        {
            PassMissedDays(until: day);
            count++;
            nextDay = day.AddDays(1);
        }

        // Bugün dahil değil: gün bitmeden kaçmış sayılmaz.
        PassMissedDays(until: today);

        return new Streak(count, restDayWeek == GetMonday(today));

        // Seri bitince döngü durur. Böylece seri yokken geçen boş günler hak harcamaz
        // ve aylarca ara verilse bile en fazla birkaç adım atılır.
        void PassMissedDays(DateOnly until)
        {
            while (count > 0 && nextDay < until)
            {
                DateOnly week = GetMonday(nextDay);

                if (restDayWeek == week)
                {
                    count = 0;
                }

                restDayWeek = week;
                nextDay = nextDay.AddDays(1);
            }
        }
    }

    // DayOfWeek pazarı 0 sayar. Kaydırınca pazartesi 0, pazar 6 olur.
    private static DateOnly GetMonday(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
}
