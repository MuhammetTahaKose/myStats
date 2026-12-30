namespace MyStats.Domain.Tests;

public class StreakTests
{
    // 5 Ocak 2026 pazartesidir. Aşağıdaki günler bu haftanındır.
    private static readonly DateOnly Monday = new(2026, 1, 5);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly DateOnly Wednesday = Monday.AddDays(2);
    private static readonly DateOnly Thursday = Monday.AddDays(3);
    private static readonly DateOnly Friday = Monday.AddDays(4);
    private static readonly DateOnly Saturday = Monday.AddDays(5);
    private static readonly DateOnly Sunday = Monday.AddDays(6);
    private static readonly DateOnly NextMonday = Monday.AddDays(7);

    [Fact]
    public void NoWorkedDays_GiveNoStreak()
    {
        Assert.Equal(new Streak(0, IsRestDayUsed: false), Streak.FromWorkedDays([], Monday));
    }

    // Her sayı, o gün bittikten sonraki seridir. Bu yüzden ertesi sabahtan bakılır.
    [Theory]
    [InlineData(0, 1)] // pazartesi 25 dakika
    [InlineData(1, 2)] // salı 25 dakika
    [InlineData(2, 2)] // çarşamba dinlenme
    [InlineData(3, 3)] // perşembe 30 dakika
    [InlineData(4, 0)] // cuma 5 dakika, yetmez
    [InlineData(5, 1)] // cumartesi 25 dakika, yeni seri
    [InlineData(6, 0)] // pazar çalışma yok, hak çarşamba kullanılmıştı
    public void ExampleWeek_MatchesThePlanDayByDay(int dayIndex, int expectedDays)
    {
        int[] workedMinutes = [25, 25, 0, 30, 5, 25, 0];

        List<DateOnly> workedDays = [];

        for (int i = 0; i <= dayIndex; i++)
        {
            if (XpRules.GetFocusXp(TimeSpan.FromMinutes(workedMinutes[i])) > 0)
            {
                workedDays.Add(Monday.AddDays(i));
            }
        }

        DateOnly nextMorning = Monday.AddDays(dayIndex + 1);

        Assert.Equal(expectedDays, Streak.FromWorkedDays(workedDays, nextMorning).Days);
    }

    [Fact]
    public void SundayAndMondayMissed_KeepStreak()
    {
        // İki gün farklı haftalarda, ikisi de kendi haftasının dinlenme günü.
        DateOnly nextTuesday = NextMonday.AddDays(1);

        Assert.Equal(
            new Streak(3, IsRestDayUsed: true),
            Streak.FromWorkedDays([Friday, Saturday, nextTuesday], nextTuesday));
    }

    [Fact]
    public void SundayMondayAndTuesdayMissed_EndStreak()
    {
        DateOnly nextWednesday = NextMonday.AddDays(2);

        Assert.Equal(0, Streak.FromWorkedDays([Friday, Saturday], nextWednesday).Days);
    }

    [Fact]
    public void TwoSeparateMissedDaysInOneWeek_StartOver()
    {
        // Salı dinlenme günü, perşembe ikinci kaçan gün.
        Assert.Equal(1, Streak.FromWorkedDays([Monday, Wednesday, Friday], Friday).Days);
    }

    [Fact]
    public void TodayWithoutWork_IsNotMissedYet()
    {
        // Hak salı kullanıldı. Perşembe sürerken seri durur, perşembe bitince sona erer.
        DateOnly[] workedDays = [Monday, Wednesday];

        Assert.Equal(new Streak(2, IsRestDayUsed: true), Streak.FromWorkedDays(workedDays, Thursday));
        Assert.Equal(0, Streak.FromWorkedDays(workedDays, Friday).Days);
    }

    [Fact]
    public void TodayWithoutWork_DoesNotUseTheRestDay()
    {
        Assert.Equal(new Streak(1, IsRestDayUsed: false), Streak.FromWorkedDays([Monday], Tuesday));
        Assert.Equal(new Streak(1, IsRestDayUsed: true), Streak.FromWorkedDays([Monday], Wednesday));
    }

    [Fact]
    public void EmptyDaysWithoutStreak_DoNotUseTheRestDay()
    {
        // Pazartesi ve salı boştu ama seri yoktu. Perşembe haftanın ilk kaçan günü sayılır.
        Assert.Equal(2, Streak.FromWorkedDays([Wednesday, Friday], Friday).Days);
    }

    [Fact]
    public void EmptyDaysAfterAnEndedStreak_DoNotUseTheRestDay()
    {
        // Geçen haftanın serisi bitti, bu hafta pazartesi ve salı da boş geçti.
        // Çarşamba başlayan yeni serinin perşembe için hâlâ dinlenme hakkı var.
        DateOnly lastMonday = Monday.AddDays(-7);

        Assert.Equal(new Streak(0, IsRestDayUsed: false), Streak.FromWorkedDays([lastMonday], Wednesday));
        Assert.Equal(2, Streak.FromWorkedDays([lastMonday, Wednesday, Friday], Friday).Days);
    }

    [Fact]
    public void NewWeek_BringsANewRestDay()
    {
        Assert.Equal(
            new Streak(6, IsRestDayUsed: false),
            Streak.FromWorkedDays([Monday, Tuesday, Thursday, Friday, Saturday, Sunday], NextMonday));
    }

    [Theory]
    [InlineData("2026-01-31", "2026-02-01")] // ay sonu
    [InlineData("2028-02-29", "2028-03-01")] // artık yıl
    [InlineData("2026-12-31", "2027-01-01")] // yıl sonu
    public void MonthAndYearChange_KeepStreak(string first, string second)
    {
        DateOnly today = DateOnly.Parse(second);

        Assert.Equal(new Streak(2, IsRestDayUsed: false), Streak.FromWorkedDays([DateOnly.Parse(first), today], today));
    }

    [Fact]
    public void WeekAcrossNewYear_HasOnlyOneRestDay()
    {
        // 30 Aralık 2026 çarşamba ile 1 Ocak 2027 cuma aynı haftadadır.
        DateOnly[] workedDays = [new(2026, 12, 29), new(2026, 12, 31)];

        Assert.Equal(2, Streak.FromWorkedDays(workedDays, new DateOnly(2027, 1, 1)).Days);
        Assert.Equal(0, Streak.FromWorkedDays(workedDays, new DateOnly(2027, 1, 2)).Days);
    }

    [Fact]
    public void RepeatedAndUnorderedDays_CountOnce()
    {
        Assert.Equal(2, Streak.FromWorkedDays([Tuesday, Monday, Tuesday], Tuesday).Days);
    }

    [Fact]
    public void DaysAfterToday_AreIgnored()
    {
        // Bilgisayarın saati geri alınırsa kayıtlarda bugünden sonraki bir gün bulunabilir.
        Assert.Equal(1, Streak.FromWorkedDays([Monday, Thursday], Monday).Days);
    }
}
