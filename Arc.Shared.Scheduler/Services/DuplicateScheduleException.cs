namespace Arc.Shared.Scheduler.Services;

public class DuplicateScheduleException : Exception
{
    public Guid ExistingId { get; }

    public DuplicateScheduleException(Guid existingId, string idempotencyKey)
        : base($"Schedule with idempotency key '{idempotencyKey}' already exists (id: {existingId})")
    {
        ExistingId = existingId;
    }
}
