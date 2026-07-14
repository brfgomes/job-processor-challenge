namespace JobProcessor.IntegrationTests.Fixtures;

[CollectionDefinition(Name)]
public sealed class JobProcessorCollection : ICollectionFixture<JobProcessorFixture>
{
    public const string Name = "JobProcessor";
}
