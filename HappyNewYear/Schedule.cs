using System.Globalization;

namespace HappyNewYear;

public enum Stage { Off, Warmup, Countdown, Show, Afterglow, Festival }

/// <summary>Pure timing rules. Everything is derived from the real clock, so a restart resumes correctly.</summary>
public sealed class Schedule(DateTimeOffset midnight, TimeZoneInfo zone)
{
    public const double ShowSeconds = 180;

    // Seconds before midnight, from earliest to latest.
    private static readonly int[] CountdownMarks = [3600, 1800, 600, 60, 30, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1];

    public DateTimeOffset Midnight { get; } = midnight;

    public TimeZoneInfo Zone { get; } = zone;

    public Stage StageAt(DateTimeOffset now) => (now - Midnight).TotalSeconds switch
    {
        < -3600 => Stage.Off,
        < -60 => Stage.Warmup,
        < 0 => Stage.Countdown,
        < ShowSeconds => Stage.Show,
        < 3600 => Stage.Afterglow,
        < 3 * 86400 => Stage.Festival,
        _ => Stage.Off,
    };

    /// <summary>The latest countdown mark passed between two updates, if any.</summary>
    public int? MarkCrossed(DateTimeOffset previous, DateTimeOffset now)
    {
        var before = (Midnight - previous).TotalSeconds;
        var after = (Midnight - now).TotalSeconds;
        if (after <= 0) { return null; }

        int? crossed = null;
        foreach (var mark in CountdownMarks)
        {
            if (before > mark && after <= mark) { crossed = mark; }
        }

        return crossed;
    }

    public string LocalDate(DateTimeOffset now) =>
        TimeZoneInfo.ConvertTime(now, Zone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>HNY_TIMEZONE and HNY_DATE override the defaults, e.g. for Chinese New Year (2027-02-06).</summary>
    public static Schedule FromEnvironment()
    {
        var zoneId = Environment.GetEnvironmentVariable("HNY_TIMEZONE") ?? "Asia/Shanghai";
        var date = Environment.GetEnvironmentVariable("HNY_DATE") ?? "2027-01-01";
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        var local = DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return new Schedule(new DateTimeOffset(local, zone.GetUtcOffset(local)), zone);
    }
}
