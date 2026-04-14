using Npgsql;

namespace Arc.Shared.Scheduler.IntegrationTests;

[Collection("Postgres")]
public class DatabaseMigrationTests
{
    private readonly PostgresFixture _fixture;

    public DatabaseMigrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Schedules_Table_Exists()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'schedules')", conn);
        var result = await cmd.ExecuteScalarAsync();

        Assert.True((bool)result!);
    }

    [Fact]
    public async Task ScheduleExecutions_Table_Exists()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'schedule_executions')", conn);
        var result = await cmd.ExecuteScalarAsync();

        Assert.True((bool)result!);
    }

    [Theory]
    [InlineData("id")]
    [InlineData("system")]
    [InlineData("type")]
    [InlineData("status")]
    [InlineData("correlation_id")]
    [InlineData("idempotency_key")]
    [InlineData("payload")]
    [InlineData("trigger_at")]
    [InlineData("expires_at")]
    [InlineData("recurrence_expression")]
    [InlineData("retry_count")]
    [InlineData("max_retries")]
    [InlineData("last_fired_at")]
    [InlineData("next_trigger_at")]
    [InlineData("created_at")]
    [InlineData("updated_at")]
    [InlineData("version")]
    public async Task Schedules_Table_Has_Column(string columnName)
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'schedules' AND column_name = @col)", conn);
        cmd.Parameters.AddWithValue("col", columnName);
        var result = await cmd.ExecuteScalarAsync();

        Assert.True((bool)result!, $"Column '{columnName}' should exist on schedules table");
    }

    [Theory]
    [InlineData("id")]
    [InlineData("schedule_id")]
    [InlineData("execution_number")]
    [InlineData("outcome")]
    [InlineData("executed_at")]
    [InlineData("completed_at")]
    [InlineData("duration_ms")]
    [InlineData("trigger_source")]
    [InlineData("error_message")]
    [InlineData("created_at")]
    public async Task ScheduleExecutions_Table_Has_Column(string columnName)
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'schedule_executions' AND column_name = @col)", conn);
        cmd.Parameters.AddWithValue("col", columnName);
        var result = await cmd.ExecuteScalarAsync();

        Assert.True((bool)result!, $"Column '{columnName}' should exist on schedule_executions table");
    }

    [Theory]
    [InlineData("promote_to_ready")]
    [InlineData("claim_schedule")]
    [InlineData("claim_due_schedules")]
    [InlineData("recover_stuck_schedules")]
    [InlineData("notify_schedule_ready")]
    public async Task PgFunction_Exists(string functionName)
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM information_schema.routines WHERE routine_name = @name AND routine_type = 'FUNCTION')", conn);
        cmd.Parameters.AddWithValue("name", functionName);
        var result = await cmd.ExecuteScalarAsync();

        Assert.True((bool)result!, $"PG function '{functionName}' should exist");
    }

    [Fact]
    public async Task IdempotencyKey_Has_Unique_Constraint()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(@"
            SELECT EXISTS (
                SELECT 1 FROM pg_indexes
                WHERE tablename = 'schedules'
                AND indexdef LIKE '%idempotency_key%'
                AND indexdef LIKE '%UNIQUE%'
            )", conn);
        var result = await cmd.ExecuteScalarAsync();

        Assert.True((bool)result!, "idempotency_key should have a unique constraint");
    }
}
