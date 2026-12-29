using ShiftTally;
using Xunit;

public class PlannerTests
{
    private static readonly DateTime Monday = new(2026, 2, 2, 8, 0, 0);
    private static readonly Shift Day = new("W01", Monday, Monday.AddHours(8));

    private static List<Week> Run(params Shift[] shifts) =>
        Planner.Calculate(new Schedule(40, 11, 12, [.. shifts]));

    [Fact]
    public void ExactlyFortyHoursHasNoOvertime()
    {
        var days = Enumerable.Range(0, 5).Select(i =>
            new Shift("W01", Monday.AddDays(i), Day.End.AddDays(i))).ToArray();
        var week = Assert.Single(Run(days));
        Assert.Equal(2400, week.RegularMinutes);
        Assert.Equal(0, week.OvertimeMinutes);
    }

    [Fact]
    public void BreakAcrossWeekBoundaryDeductsMinutesOnBothSides()
    {
        var midnight = Monday.AddDays(7).Date;
        var shift = new Shift("W01", midnight.AddHours(-2), midnight.AddHours(6),
                              midnight.AddMinutes(-15), midnight.AddMinutes(15));
        var weeks = Planner.Calculate(new Schedule(1, 11, 12, [shift]));
        Assert.Equal(new Week("W01", new(2026, 2, 2), 105, 45), weeks[0]);
        Assert.Equal(new Week("W01", new(2026, 2, 9), 345, 285), weeks[1]);
    }

    [Fact]
    public void IndependentWorkersCanShareTheSameTime()
    {
        var rows = Planner.Csv(Run(Day with { Worker = "W02" }, Day)).ToArray();
        Assert.Equal("W01,2026-02-02,480,0,480", rows[1]);
        Assert.Equal("W02,2026-02-02,480,0,480", rows[2]);
    }

    [Theory]
    [InlineData(-1, "overlapping")]
    [InlineData(0, "rest")]
    [InlineData(659, "rest")]
    public void SortsBeforeCheckingRest(int gap, string reason)
    {
        var start = Day.End.AddMinutes(gap);
        var next = new Shift("W01", start, start.AddHours(1));
        var error = Assert.Throws<InvalidDataException>(() => Run(next, Day));
        Assert.Contains(reason, error.Message);
    }

    [Fact]
    public void ExactRestAndMaximumLengthAreAllowed()
    {
        var next = new Shift("W01", Day.End.AddHours(11), Day.End.AddHours(23));
        Assert.Equal(1200, Assert.Single(Run(next, Day)).PaidMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(721)]
    [InlineData(-1)]
    public void InvalidLength(int minutes) =>
        Assert.Throws<InvalidDataException>(() => Run(Day with { End = Monday.AddMinutes(minutes) }));

    [Theory]
    [InlineData("=SUM(A1)")]
    [InlineData("A,B")]
    [InlineData("A\n")]
    public void UnsafeCsvIdentifier(string id) =>
        Assert.Throws<InvalidDataException>(() => Run(Day with { Worker = id }));

    [Fact]
    public void IncompleteBreakIsRejected() =>
        Assert.Throws<InvalidDataException>(() => Run(Day with { BreakStart = Monday.AddHours(1) }));

    [Fact]
    public void TimezoneIsExplicitlyUnsupported() =>
        Assert.Throws<InvalidDataException>(() => Run(Day with { Start = DateTime.SpecifyKind(Monday, DateTimeKind.Utc) }));
}
