using System.Net;
using System.Net.Http.Json;
using JobProcessor.Application.Dtos;
using JobProcessor.IntegrationTests.Fixtures;
using JobProcessor.IntegrationTests.Support;
using MongoDB.Bson;
using MongoDB.Driver;

namespace JobProcessor.IntegrationTests;

[Collection(JobProcessorCollection.Name)]
public sealed class JobEndpointsTests(JobProcessorFixture fixture)
{
    [Fact]
    public async Task PostJobs_PersistsPendingJobInMongo_AndPublishesJobCreated()
    {
        // Stopped worker: the job must stay Pending and the message stay observable.
        await fixture.EnsureWorkerStoppedAsync();

        await using var probe = await JobCreatedProbe.BindAsync(
            fixture.RabbitMqHost, fixture.RabbitMqPort, fixture.RabbitMqUsername, fixture.RabbitMqPassword);

        var response = await fixture.ApiClient.PostAsJsonAsync("/jobs", new
        {
            type = "SendEmail",
            payload = """{"to":"user@example.com"}""",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<JobResponse>();
        Assert.NotNull(created);
        Assert.Equal($"/jobs/{created.Id}", response.Headers.Location?.ToString());
        Assert.Equal("Pending", created.Status);

        var document = await FindJobDocumentAsync(created.Id);
        Assert.NotNull(document);
        Assert.Equal("Pending", document["status"].AsString);
        Assert.Equal("SendEmail", document["type"].AsString);
        Assert.Equal(0, document["attempts"].AsInt32);

        var (jobId, type) = await probe.WaitForJobCreatedAsync(TimeSpan.FromSeconds(15));
        Assert.Equal(created.Id, jobId);
        Assert.Equal("SendEmail", type);
    }

    [Fact]
    public async Task GetJob_WhenJobDoesNotExist_Returns404()
    {
        var response = await fixture.ApiClient.GetAsync($"/jobs/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<BsonDocument?> FindJobDocumentAsync(Guid id)
    {
        var client = new MongoClient(fixture.MongoConnectionString);
        var jobs = client.GetDatabase(fixture.MongoDatabaseName).GetCollection<BsonDocument>("jobs");
        var filter = new BsonDocument("_id", new BsonBinaryData(id, GuidRepresentation.Standard));

        return await jobs.Find(filter).FirstOrDefaultAsync();
    }
}
