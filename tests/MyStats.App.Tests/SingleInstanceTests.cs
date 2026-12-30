namespace MyStats.App.Tests;

public class SingleInstanceTests
{
    // Testler aynı anda çalışabilir, her biri kendi adını kullanır.
    private readonly string _name = $"myStats-test-{Guid.NewGuid()}";

    [Fact]
    public void Second_IsNotFirst()
    {
        using SingleInstance first = new(_name);
        using SingleInstance second = new(_name);

        Assert.True(first.IsFirst);
        Assert.False(second.IsFirst);
    }

    [Fact]
    public void AfterFirstCloses_NextIsFirst()
    {
        new SingleInstance(_name).Dispose();
        using SingleInstance next = new(_name);

        Assert.True(next.IsFirst);
    }

    [Fact]
    public void DifferentNames_DoNotBlockEachOther()
    {
        using SingleInstance release = new(_name);
        using SingleInstance debug = new($"{_name}-dev");

        Assert.True(debug.IsFirst);
    }

    [Fact]
    public void EveryRequest_ReachesFirst()
    {
        using SingleInstance first = new(_name);
        using SingleInstance second = new(_name);
        using AutoResetEvent shown = new(false);
        first.WhenAskedToShow(() => shown.Set());

        second.AskFirstToShow();
        Assert.True(shown.WaitOne(TimeSpan.FromSeconds(10)));

        second.AskFirstToShow();
        Assert.True(shown.WaitOne(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void RequestBeforeFirstIsReady_IsNotLost()
    {
        using SingleInstance first = new(_name);
        using SingleInstance second = new(_name);
        using AutoResetEvent shown = new(false);

        second.AskFirstToShow();
        first.WhenAskedToShow(() => shown.Set());

        Assert.True(shown.WaitOne(TimeSpan.FromSeconds(10)));
    }
}
