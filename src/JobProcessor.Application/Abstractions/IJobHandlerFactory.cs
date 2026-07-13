namespace JobProcessor.Application.Abstractions;

public interface IJobHandlerFactory
{
    /// <summary>Resolves the handler for a job type, or null for an unknown type.</summary>
    IJobHandler? Resolve(string jobType);
}
