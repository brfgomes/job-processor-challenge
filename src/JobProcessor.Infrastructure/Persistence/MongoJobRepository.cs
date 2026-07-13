using JobProcessor.Application.Abstractions;
using JobProcessor.Domain;
using MongoDB.Driver;

namespace JobProcessor.Infrastructure.Persistence;

public class MongoJobRepository(IMongoDatabase database) : IJobRepository
{
    private const string CollectionName = "jobs";
    private readonly IMongoCollection<Job> _jobs = database.GetCollection<Job>(CollectionName);

    public async Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _jobs
            .Find(j => j.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task InsertAsync(Job job, CancellationToken cancellationToken = default)
    {
        return _jobs.InsertOneAsync(job, cancellationToken: cancellationToken);
    }

    public async Task<Job?> TryClaimAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var filter = Builders<Job>.Filter.Eq(j => j.Id, id)
                     & Builders<Job>.Filter.Eq(j => j.Status, JobStatus.Pending);

        var update = Builders<Job>.Update
            .Set(j => j.Status, JobStatus.Processing)
            .Set(j => j.UpdatedAt, DateTime.UtcNow);

        // Filter + update in a single FindOneAndUpdate: only one worker can win
        // the Pending -> Processing transition, the others get null back.
        return await _jobs.FindOneAndUpdateAsync(
            filter,
            update,
            new FindOneAndUpdateOptions<Job> { ReturnDocument = ReturnDocument.After },
            cancellationToken);
    }

    public async Task UpdateAsync(Job job, CancellationToken cancellationToken = default)
    {
        await _jobs.ReplaceOneAsync(j => j.Id == job.Id, job, cancellationToken: cancellationToken);
    }
}
