using Arc.Shared.Scheduler.DTOs.Requests;
using FluentValidation;

namespace Arc.Shared.Scheduler.Validators;

public class CreateScheduleRequestValidator : AbstractValidator<CreateScheduleRequest>
{
    public CreateScheduleRequestValidator()
    {
        RuleFor(x => x.Type).NotEmpty().MaximumLength(128);
        RuleFor(x => x.CorrelationId).NotEmpty().MaximumLength(256);
        RuleFor(x => x.TriggerAt).GreaterThan(DateTimeOffset.UtcNow)
            .WithMessage("TriggerAt must be in the future");
        RuleFor(x => x.Payload).NotNull();

        When(x => !string.IsNullOrEmpty(x.RecurrenceExpression), () =>
        {
            RuleFor(x => x.MaxRetries).GreaterThan(0)
                .WithMessage("MaxRetries required for recurring schedules");
            RuleFor(x => x.ExpiresAt).NotNull()
                .WithMessage("ExpiresAt required for recurring schedules")
                .GreaterThan(x => x.TriggerAt);
        });
    }
}
