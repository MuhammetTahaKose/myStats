namespace MyStats.Domain.Tests;

public class LevelProgressTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 50)]
    [InlineData(3, 150)]
    [InlineData(5, 500)]
    [InlineData(10, 2_250)]
    [InlineData(20, 9_500)]
    [InlineData(30, 21_750)]
    [InlineData(50, 61_250)]
    public void Level_StartsExactlyAtItsTotalXp(int level, int totalXp)
    {
        Assert.Equal(totalXp, LevelProgress.GetTotalXpForLevel(level));
        Assert.Equal(level, LevelProgress.FromTotalXp(totalXp).Level);
    }

    [Theory]
    [InlineData(49, 1)]
    [InlineData(149, 2)]
    [InlineData(499, 4)]
    [InlineData(2_249, 9)]
    [InlineData(61_249, 49)]
    public void OneXpBeforeTheBoundary_StaysAtPreviousLevel(int totalXp, int expectedLevel)
    {
        Assert.Equal(expectedLevel, LevelProgress.FromTotalXp(totalXp).Level);
    }

    // 2. seviye 50 XP'de başlar, 3. seviye 150 XP'de: aradaki yol 100 XP.
    [Theory]
    [InlineData(0, 0, 50, 0.0)]
    [InlineData(49, 49, 1, 0.98)]
    [InlineData(50, 0, 100, 0.0)]
    [InlineData(75, 25, 75, 0.25)]
    [InlineData(149, 99, 1, 0.99)]
    [InlineData(150, 0, 150, 0.0)]
    public void ProgressInsideLevel_IsMeasuredFromLevelStart(
        int totalXp, int xpIntoLevel, int xpToNextLevel, double ratio)
    {
        LevelProgress progress = LevelProgress.FromTotalXp(totalXp);

        Assert.Equal(xpIntoLevel, progress.XpIntoLevel);
        Assert.Equal(xpToNextLevel, progress.XpToNextLevel);
        Assert.Equal(ratio, progress.Ratio, precision: 10);
    }

    [Fact]
    public void NegativeTotalXp_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LevelProgress.FromTotalXp(-1));
    }

    [Fact]
    public void LevelBelowOne_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LevelProgress.GetTotalXpForLevel(0));
    }
}
