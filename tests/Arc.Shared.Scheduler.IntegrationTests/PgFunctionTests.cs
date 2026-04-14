using Npgsql;

namespace Arc.Shared.Scheduler.IntegrationTests;

[Collection("Postgres")]
public class PgFunctionTests
{
    private readonly PostgresFixture _fixture;

    public PgFunctionTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<Guid> InsertScheduleAsync(NpgsqlConnection conn, int status, DateTimeOffset nextTriggerAt, DateTimeOffset? updatedAt = null)
    {
        var id = Guid.NewGuid();
        var now = updatedAt ?? DateTimeOffset.UtcNow;

        await using var cmd = new NpgsqlCommand(@"
            INSERT INTO schedules (id, system, type, status, correlation_id, idempotency_key, payload, trigger_at, next_trigger_at, created_at, updated_at, version)
            VALUES (@id, 'test', 'test-type', @status, @corr, @idem, '{}'::jsonb, @trigger, @next, @now, @updated, 1)", conn);

        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("status", status);
        cmd.Parameters.AddWithValue("corr", $"corr-{id}");
        cmd.Parameters.AddWithValue("idem", $"idem-{id}");
        cmd.Parameters.AddWithValue("trigger", nextTriggerAt);
        cmd.Parameters.AddWithValue("next", nextTriggerAt);
        cmd.Parameters.AddWithValue("now", DateTimeOffset.UtcNow);
        cmd.Parameters.AddWithValue("updated", now);

        await cmd.ExecuteNonQueryAsync();
        return id;
    }

    private async Task<int> GetStatusAsync(NpgsqlConnection conn, Guid id)
    {
        await using var cmd = new NpgsqlCommand("SELECT status FROM schedules WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        var result = await cmd.ExecuteScalarAsync();
        return (int)result!;
    }

    [Fact]
    public async Task PromoteToReady_ActiveScheduleWithinWindow_BecomesReady()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        // Insert Active (1) schedule with next_trigger_at within 5 minutes
        var id = await InsertScheduleAsync(conn, status: 1, nextTriggerAt: DateTimeOffset.UtcNow.AddMinutes(3));

        // Call promote_to_ready
        await using var cmd = new NpgsqlCommand("SELECT promote_to_ready()", conn);
        await cmd.ExecuteScalarAsync();

        // Verify status is now Ready (7)
        var status = await GetStatusAsync(conn, id);
        Assert.Equal(7, status);
    }

    [Fact]
    public async Task PromoteToReady_ActiveScheduleBeyondWindow_StaysActive()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        // Insert Active (1) schedule with next_trigger_at > 5 minutes away
        var id = await InsertScheduleAsync(conn, status: 1, nextTriggerAt: DateTimeOffset.UtcNow.AddMinutes(30));

        // Call promote_to_ready
        await using var cmd = new NpgsqlCommand("SELECT promote_to_ready()", conn);
        await cmd.ExecuteScalarAsync();

        // Verify status is still Active (1)
        var status = await GetStatusAsync(conn, id);
        Assert.Equal(1, status);
    }

    [Fact]
    public async Task PromoteToReady_ReturnsAffectedCount()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        // Insert two Active schedules within window
        await InsertScheduleAsync(conn, status: 1, nextTriggerAt: DateTimeOffset.UtcNow.AddMinutes(1));
        await InsertScheduleAsync(conn, status: 1, nextTriggerAt: DateTimeOffset.UtcNow.AddMinutes(2));

        await using var cmd = new NpgsqlCommand("SELECT promote_to_ready()", conn);
        var result = await cmd.ExecuteScalarAsync();

        Assert.True((int)result! >= 2, $"Expected at least 2 promoted, got {result}");
    }

    [Fact]
    public async Task ClaimSchedule_ReadySchedule_BecomesExecuting()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        // Insert Ready (7) schedule
        var id = await InsertScheduleAsync(conn, status: 7, nextTriggerAt: DateTimeOffset.UtcNow);

        // Claim it
        await using var cmd = new NpgsqlCommand("SELECT schedule_id FROM claim_schedule(@id)", conn);
        cmd.Parameters.AddWithValue("id", id);
        var claimedId = await cmd.ExecuteScalarAsync();

        Assert.NotNull(claimedId);
        Assert.Equal(id, (Guid)claimedId);

        // Verify status is Executing (2)
        var status = await GetStatusAsync(conn, id);
        Assert.Equal(2, status);
    }

    [Fact]
    public async Task ClaimSchedule_ActiveSchedule_BecomesExecuting()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        // Insert Active (1) schedule
        var id = await InsertScheduleAsync(conn, status: 1, nextTriggerAt: DateTimeOffset.UtcNow);

        // Claim it
        await using var cmd = new NpgsqlCommand("SELECT schedule_id FROM claim_schedule(@id)", conn);
        cmd.Parameters.AddWithValue("id", id);
        var claimedId = await cmd.ExecuteScalarAsync();

        Assert.NotNull(claimedId);

        // Verify status is Executing (2)
        var status = await GetStatusAsync(conn, id);
        Assert.Equal(2, status);
    }

    [Fact]
    public async Task ClaimSchedule_CompletedSchedule_ReturnsEmpty()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        // Insert Completed (3) schedule
        var id = await InsertScheduleAsync(conn, status: 3, nextTriggerAt: DateTimeOffset.UtcNow);

        // Try to claim it
        await using var cmd = new NpgsqlCommand("SELECT schedule_id FROM claim_schedule(@id)", conn);
        cmd.Parameters.AddWithValue("id", id);
        var claimedId = await cmd.ExecuteScalarAsync();

        // Should not return a row (completed schedules can't be claimed)
        Assert.True(claimedId == null || claimedId == DBNull.Value,
            "Completed schedule should not be claimable");
    }

    [Fact]
    public async Task ClaimDueSchedules_ClaimsBatchOfDueSchedules()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        // Insert schedules that are due (next_trigger_at in the past)
        var id1 = await InsertScheduleAsync(conn, status: 7, nextTriggerAt: DateTimeOffset.UtcNow.AddMinutes(-5));
        var id2 = await InsertScheduleAsync(conn, status: 1, nextTriggerAt: DateTimeOffset.UtcNow.AddMinutes(-2));

        // Claim due schedules
        var claimedIds = new List<Guid>();
        await using var cmd = new NpgsqlCommand("SELECT schedule_id FROM claim_due_schedules(50)", conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            claimedIds.Add(reader.GetGuid(0));
        }
        await reader.CloseAsync();

        Assert.Contains(id1, claimedIds);
        Assert.Contains(id2, claimedIds);

        // Both should be Executing (2)
        var status1 = await GetStatusAsync(conn, id1);
        var status2 = await GetStatusAsync(conn, id2);
        Assert.Equal(2, status1);
        Assert.Equal(2, status2);
    }

    [Fact]
    public async Task RecoverStuckSchedules_ExecutingOver5Min_BecomesActive()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        // Insert Executing (2) schedule with updated_at > 5 minutes ago
        var stuckTime = DateTimeOffset.UtcNow.AddMinutes(-10);
        var id = await InsertScheduleAsync(conn, status: 2, nextTriggerAt: DateTimeOffset.UtcNow, updatedAt: stuckTime);

        // Recover stuck schedules
        await using var cmd = new NpgsqlCommand("SELECT recover_stuck_schedules()", conn);
        var recovered = await cmd.ExecuteScalarAsync();

        Assert.True((int)recovered! >= 1, $"Expected at least 1 recovered, got {recovered}");

        // Verify status is now Active (1)
        var status = await GetStatusAsync(conn, id);
        Assert.Equal(1, status);
    }

    [Fact]
    public async Task RecoverStuckSchedules_RecentlyExecuting_StaysExecuting()
    {
        await using var conn = new NpgsqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        // Insert Executing (2) schedule with recent updated_at
        var id = await InsertScheduleAsync(conn, status: 2, nextTriggerAt: DateTimeOffset.UtcNow, updatedAt: DateTimeOffset.UtcNow);

        // Recover stuck schedules
        await using var cmd = new NpgsqlCommand("SELECT recover_stuck_schedules()", conn);
        await cmd.ExecuteScalarAsync();

        // Verify status is still Executing (2)
        var status = await GetStatusAsync(conn, id);
        Assert.Equal(2, status);
    }
}
