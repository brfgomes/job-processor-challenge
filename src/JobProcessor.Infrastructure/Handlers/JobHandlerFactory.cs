using JobProcessor.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace JobProcessor.Infrastructure.Handlers;

public sealed class JobHandlerFactory(IServiceProvider serviceProvider) : IJobHandlerFactory
{
    public IJobHandler? Resolve(string jobType) => serviceProvider.GetKeyedService<IJobHandler>(jobType);
}
