namespace MyStats.App;

/// <summary>Çalışılan sürenin ekrandaki yazılışı: "25 dk", "1 sa 28 dk".</summary>
public static class DurationText
{
    public static string Format(TimeSpan duration)
    {
        // Aşağı yuvarlanır: 24 dakika 59 saniyede bitirilen seans 25 dakika görünmez.
        int hours = (int)duration.TotalHours;
        int minutes = duration.Minutes;

        if (hours == 0)
        {
            return $"{minutes} dk";
        }

        return minutes == 0 ? $"{hours} sa" : $"{hours} sa {minutes} dk";
    }
}
