using System.Text.RegularExpressions;

namespace Arc.Shared.Scheduler.Services;

public static class RecurrenceParser
{
    private static readonly Regex RatePattern = new(
        @"^rate\((\d+)\s+(seconds?|minutes?|hours?|days?)\)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static DateTimeOffset? CalculateNextTrigger(
        string? recurrenceExpression,
        DateTimeOffset lastFired)
    {
        if (string.IsNullOrWhiteSpace(recurrenceExpression))
            return null;

        var interval = ParseInterval(recurrenceExpression);
        if (interval == null)
            return null;

        return lastFired.Add(interval.Value);
    }

    public static TimeSpan? ParseInterval(string recurrenceExpression)
    {
        var match = RatePattern.Match(recurrenceExpression.Trim());
        if (!match.Success)
            return null;

        var value = int.Parse(match.Groups[1].Value);
        var unit = match.Groups[2].Value.ToLowerInvariant().TrimEnd('s');

        return unit switch
        {
            "second" => TimeSpan.FromSeconds(value),
            "minute" => TimeSpan.FromMinutes(value),
            "hour" => TimeSpan.FromHours(value),
            "day" => TimeSpan.FromDays(value),
            _ => null
        };
    }

    public static bool IsValid(string? recurrenceExpression)
    {
        if (string.IsNullOrWhiteSpace(recurrenceExpression))
            return true;

        return RatePattern.IsMatch(recurrenceExpression.Trim());
    }
}
