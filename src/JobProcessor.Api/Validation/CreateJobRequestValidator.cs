using System.Text.Json;
using FluentValidation;
using JobProcessor.Application.Dtos;

namespace JobProcessor.Api.Validation;

public class CreateJobRequestValidator : AbstractValidator<CreateJobRequest>
{
    public CreateJobRequestValidator()
    {
        RuleFor(r => r.Type)
            .NotEmpty()
            .WithMessage("Job type must not be empty.");

        RuleFor(r => r.Payload)
            .Must(NotBeNullOrUndefined)
            .WithMessage("Job payload must not be empty.");
    }

    // Unknown job types are a processing-time concern (Strategy/Factory resolve them
    // at consume time), not a creation-time validation rule.
    private static bool NotBeNullOrUndefined(JsonElement payload) =>
        payload.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null);
}
