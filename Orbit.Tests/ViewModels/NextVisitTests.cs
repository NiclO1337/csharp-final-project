using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class NextVisitTests
{
    private static readonly DateOnly _today = new(2026, 12, 7);

    [Fact]
    public void From_NoDueDate_IsWaitingRoom()
    {
        Assert.Equal(new NextVisit(NextVisitKind.WaitingRoom), NextVisit.From(null, _today));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]    // overdue: shown as today, never as "late" (no-stress rule, R14)
    [InlineData(-30)]
    public void From_DueTodayOrEarlier_IsToday(int offset)
    {
        Assert.Equal(new NextVisit(NextVisitKind.Today), NextVisit.From(_today.AddDays(offset), _today));
    }

    [Fact]
    public void From_DueTomorrow_IsTomorrow()
    {
        Assert.Equal(new NextVisit(NextVisitKind.Tomorrow), NextVisit.From(_today.AddDays(1), _today));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(24)]
    [InlineData(90)]
    public void From_DueLater_IsInThatManyDays(int offset)
    {
        Assert.Equal(new NextVisit(NextVisitKind.InDays, offset), NextVisit.From(_today.AddDays(offset), _today));
    }

    [Fact]
    public void From_AcrossNewYear_CountsCalendarDays()
    {
        Assert.Equal(new NextVisit(NextVisitKind.InDays, 25), NextVisit.From(new DateOnly(2027, 1, 1), _today));
    }
}
