using Microsoft.Extensions.DependencyInjection;

namespace Arc.Shared.Scheduler.Tests;

public class HandlerRegistryTests
{
    [Fact]
    public void Register_AndResolve_ReturnsCorrectHandler()
    {
        var registry = new HandlerRegistry();
        registry.Register<TestHandler>("test_type");

        var sp = BuildProvider();
        var handler = registry.Resolve(sp, "test_type");

        Assert.NotNull(handler);
        Assert.IsType<TestHandler>(handler);
    }

    [Fact]
    public void Resolve_UnknownType_ReturnsNull()
    {
        var registry = new HandlerRegistry();
        var sp = BuildProvider();

        Assert.Null(registry.Resolve(sp, "unknown"));
    }

    [Fact]
    public void HasHandler_RegisteredType_ReturnsTrue()
    {
        var registry = new HandlerRegistry();
        registry.Register<TestHandler>("my_type");

        Assert.True(registry.HasHandler("my_type"));
    }

    [Fact]
    public void HasHandler_UnknownType_ReturnsFalse()
    {
        var registry = new HandlerRegistry();

        Assert.False(registry.HasHandler("missing"));
    }

    [Fact]
    public void MultipleHandlers_EachResolvesCorrectly()
    {
        var registry = new HandlerRegistry();
        registry.Register<TestHandler>("type_a");
        registry.Register<AnotherTestHandler>("type_b");

        var sp = BuildProvider(registerAnother: true);

        var a = registry.Resolve(sp, "type_a");
        var b = registry.Resolve(sp, "type_b");

        Assert.IsType<TestHandler>(a);
        Assert.IsType<AnotherTestHandler>(b);
    }

    [Fact]
    public void CaseInsensitive_TypeMatching()
    {
        var registry = new HandlerRegistry();
        registry.Register<TestHandler>("MyType");

        Assert.True(registry.HasHandler("mytype"));
        Assert.True(registry.HasHandler("MYTYPE"));

        var sp = BuildProvider();
        Assert.NotNull(registry.Resolve(sp, "myTYPE"));
    }

    // ── Helpers ────────────────────────────────────────────────

    private static IServiceProvider BuildProvider(bool registerAnother = false)
    {
        var services = new ServiceCollection();
        services.AddTransient<TestHandler>();
        if (registerAnother)
            services.AddTransient<AnotherTestHandler>();
        return services.BuildServiceProvider();
    }

    public class TestHandler : IScheduleHandler
    {
        public Task HandleAsync(ScheduleContext context, CancellationToken ct) => Task.CompletedTask;
    }

    public class AnotherTestHandler : IScheduleHandler
    {
        public Task HandleAsync(ScheduleContext context, CancellationToken ct) => Task.CompletedTask;
    }
}
