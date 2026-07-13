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
            .NotEmpty()
            .WithMessage("Job payload must not be empty.")
            .Must(BeValidJson)
            .WithMessage("Job payload must be valid JSON.");
    }

    // Unknown job types are a processing-time concern (Strategy/Factory resolve them
    // at consume time), not a creation-time validation rule.
    private static bool BeValidJson(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
            return true; // NotEmpty already reports this case

        try
        {
            using var _ = JsonDocument.Parse(payload);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
