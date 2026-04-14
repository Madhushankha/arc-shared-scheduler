using Arc.Shared.Scheduler.Services;

namespace Arc.Shared.Scheduler.Tests;

public class RecurrenceParserTests
{
    // ── IsValid ────────────────────────────────────────────────

    [Theory]
    [InlineData("rate(5 minutes)")]
    [InlineData("rate(1 hour)")]
    [InlineData("rate(24 hours)")]
    [InlineData("rate(7 days)")]
    public void IsValid_ValidExpressions_ReturnsTrue(string expression)
    {
        Assert.True(RecurrenceParser.IsValid(expression));
    }

    [Theory]
    [InlineData("rate(abc)")]
    [InlineData("random string")]
    public void IsValid_InvalidExpressions_ReturnsFalse(string expression)
    {
        Assert.False(RecurrenceParser.IsValid(expression));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValid_NullOrEmpty_ReturnsTrue(string? expression)
    {
        // Null/empty is considered valid (means one-shot, no recurrence)
        Assert.True(RecurrenceParser.IsValid(expression));
    }

    // ── ParseInterval ──────────────────────────────────────────

    [Fact]
    public void ParseInterval_Rate5Minutes_Returns5Minutes()
    {
        var result = RecurrenceParser.ParseInterval("rate(5 minutes)");
        Assert.Equal(TimeSpan.FromMinutes(5), result);
    }

    [Fact]
    public void ParseInterval_Rate1Hour_Returns1Hour()
    {
        var result = RecurrenceParser.ParseInterval("rate(1 hour)");
        Assert.Equal(TimeSpan.FromHours(1), result);
    }

    [Fact]
    public void ParseInterval_Rate24Hours_Returns24Hours()
    {
        var result = RecurrenceParser.ParseInterval("rate(24 hours)");
        Assert.Equal(TimeSpan.FromHours(24), result);
    }

    [Fact]
    public void ParseInterval_Rate7Days_Returns7Days()
    {
        var result = RecurrenceParser.ParseInterval("rate(7 days)");
        Assert.Equal(TimeSpan.FromDays(7), result);
    }

    [Fact]
    public void ParseInterval_InvalidExpression_ReturnsNull()
    {
        Assert.Null(RecurrenceParser.ParseInterval("not valid"));
    }

    // ── CalculateNextTrigger ───────────────────────────────────

    [Fact]
    public void CalculateNextTrigger_ValidExpression_ReturnsOffsetFromLastFired()
    {
        var lastFired = new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var result = RecurrenceParser.CalculateNextTrigger("rate(5 minutes)", lastFired);

        Assert.NotNull(result);
        Assert.Equal(lastFired.AddMinutes(5), result!.Value);
    }

    [Fact]
    public void CalculateNextTrigger_NullExpression_ReturnsNull()
    {
        var lastFired = DateTimeOffset.UtcNow;
        Assert.Null(RecurrenceParser.CalculateNextTrigger(null, lastFired));
    }

    [Fact]
    public void CalculateNextTrigger_EmptyExpression_ReturnsNull()
    {
        var lastFired = DateTimeOffset.UtcNow;
        Assert.Null(RecurrenceParser.CalculateNextTrigger("", lastFired));
    }

    [Fact]
    public void CalculateNextTrigger_InvalidExpression_ReturnsNull()
    {
        var lastFired = DateTimeOffset.UtcNow;
        Assert.Null(RecurrenceParser.CalculateNextTrigger("bad expr", lastFired));
    }
}
