using System.Text.RegularExpressions;

namespace ShiftTally;

public record Shift(string Worker, DateTime Start, DateTime End,
                    DateTime? BreakStart = null, DateTime? BreakEnd = null);

public record Schedule(int WeeklyHours, int MinimumRestHours, int MaxShiftHours, List<Shift> Shifts);

public record Week(string Worker, DateOnly Monday, int PaidMinutes, int OvertimeMinutes)
{
    public int RegularMinutes => PaidMinutes - OvertimeMinutes;
}

public static class Planner
{
    public static List<Week> Calculate(Schedule plan)
    {
        if (plan.WeeklyHours is < 1 or > 168 || plan.MinimumRestHours is < 0 or > 48 ||
            plan.MaxShiftHours is < 1 or > 24)
            throw new InvalidDataException("Check weekly hours (1-168), rest (0-48) and shift limit (1-24).");
        if (plan.Shifts is not { Count: > 0 })
            throw new InvalidDataException("At least one shift is required.");

        foreach (var shift in plan.Shifts)
        {
            if (shift?.Worker is null || !Regex.IsMatch(shift.Worker, @"\A[A-Z][A-Z0-9_-]{0,23}\z"))
                throw new InvalidDataException("Worker IDs must start with A-Z and use only A-Z, 0-9, _ or -.");
            Validate(shift, plan.MaxShiftHours);
        }

        var report = new List<Week>();
        foreach (var group in plan.Shifts.GroupBy(s => s.Worker).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var minutes = new SortedDictionary<DateOnly, int>();
            Shift? previous = null;
            foreach (var shift in group.OrderBy(s => s.Start))
            {
                if (previous != null)
                {
                    var rest = shift.Start - previous.End;
                    if (rest < TimeSpan.Zero)
                        throw new InvalidDataException($"{group.Key} has overlapping shifts at {shift.Start:s}.");
                    if (rest < TimeSpan.FromHours(plan.MinimumRestHours))
                        throw new InvalidDataException($"{group.Key} needs more rest before {shift.Start:s}.");
                }

                AddPaidTime(minutes, shift.Start, shift.BreakStart ?? shift.End);
                if (shift.BreakEnd is DateTime resume)
                    AddPaidTime(minutes, resume, shift.End);
                previous = shift;
            }

            foreach (var (week, paid) in minutes)
                report.Add(new Week(group.Key, week, paid, Math.Max(0, paid - plan.WeeklyHours * 60)));
        }
        return report;
    }

    private static void Validate(Shift shift, int maxHours)
    {
        foreach (var time in new[] { shift.Start, shift.End, shift.BreakStart, shift.BreakEnd })
            if (time is DateTime t && (t.Kind != DateTimeKind.Unspecified ||
                t.Year is < 2000 or > 2099 || t.Ticks % TimeSpan.TicksPerMinute != 0))
                throw new InvalidDataException($"{shift.Worker} needs local whole minutes in 2000-2099.");

        if (shift.Start >= shift.End || shift.End - shift.Start > TimeSpan.FromHours(maxHours))
            throw new InvalidDataException($"{shift.Worker} has an invalid shift length at {shift.Start:s}.");

        if (shift.BreakStart == null && shift.BreakEnd == null) return;
        if (shift.BreakStart is not DateTime start || shift.BreakEnd is not DateTime end ||
            start <= shift.Start || start >= end || end >= shift.End)
            throw new InvalidDataException($"{shift.Worker} needs a complete break inside the shift.");
    }

    private static void AddPaidTime(SortedDictionary<DateOnly, int> totals, DateTime from, DateTime until)
    {
        while (from < until)
        {
            int daysSinceMonday = ((int)from.DayOfWeek + 6) % 7;
            var monday = DateOnly.FromDateTime(from).AddDays(-daysSinceMonday);
            var boundary = monday.AddDays(7).ToDateTime(TimeOnly.MinValue);
            var end = until < boundary ? until : boundary;
            totals[monday] = totals.GetValueOrDefault(monday) + (int)(end - from).TotalMinutes;
            from = end;
        }
    }

    public static IEnumerable<string> Csv(IEnumerable<Week> weeks)
    {
        yield return "worker,week_start,regular_minutes,overtime_minutes,paid_minutes";
        foreach (var w in weeks)
            yield return FormattableString.Invariant(
                $"{w.Worker},{w.Monday:yyyy-MM-dd},{w.RegularMinutes},{w.OvertimeMinutes},{w.PaidMinutes}");
    }
}
