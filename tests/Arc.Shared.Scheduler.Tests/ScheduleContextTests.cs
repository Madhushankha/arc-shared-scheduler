using System.Text.Json;

namespace Arc.Shared.Scheduler.Tests;

public class ScheduleContextTests
{
    [Fact]
    public void GetPayload_ValidJson_DeserializesCorrectly()
    {
        var context = new ScheduleContext
        {
            Payload = JsonSerializer.Serialize(new { Name = "test", Value = 42 })
        };

        var result = context.GetPayload<TestPayload>();

        Assert.Equal("test", result.Name);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void GetPayload_ComplexNestedJson_DeserializesCorrectly()
    {
        var nested = new NestedPayload
        {
            Title = "report",
            Inner = new InnerPayload { Id = 7, Tags = new[] { "a", "b" } }
        };
        var context = new ScheduleContext
        {
            Payload = JsonSerializer.Serialize(nested)
        };

        var result = context.GetPayload<NestedPayload>();

        Assert.Equal("report", result.Title);
        Assert.NotNull(result.Inner);
        Assert.Equal(7, result.Inner!.Id);
        Assert.Equal(new[] { "a", "b" }, result.Inner.Tags);
    }

    [Fact]
    public void Properties_SetViaInit_AreRetained()
    {
        var id = Guid.NewGuid();
        var firedAt = DateTimeOffset.UtcNow;

        var context = new ScheduleContext
        {
            ScheduleId = id,
            System = "billing",
            Type = "invoice",
            CorrelationId = "corr-123",
            Payload = "{\"key\":\"val\"}",
            ExecutionNumber = 3,
            FiredAt = firedAt
        };

        Assert.Equal(id, context.ScheduleId);
        Assert.Equal("billing", context.System);
        Assert.Equal("invoice", context.Type);
        Assert.Equal("corr-123", context.CorrelationId);
        Assert.Equal("{\"key\":\"val\"}", context.Payload);
        Assert.Equal(3, context.ExecutionNumber);
        Assert.Equal(firedAt, context.FiredAt);
    }

    // ── Helper DTOs ────────────────────────────────────────────

    private class TestPayload
    {
        public string Name { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    private class NestedPayload
    {
        public string Title { get; set; } = string.Empty;
        public InnerPayload? Inner { get; set; }
    }

    private class InnerPayload
    {
        public int Id { get; set; }
        public string[] Tags { get; set; } = Array.Empty<string>();
    }
}
