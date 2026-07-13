using System.Runtime.CompilerServices;
using JobProcessor.Domain;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace JobProcessor.Infrastructure.Persistence;

/// <summary>
/// BSON mapping for the Job entity, kept here so the Domain stays free of persistence attributes.
/// </summary>
public static class JobClassMap
{
    public static void Register()
    {
        BsonClassMap.TryRegisterClassMap<Job>(cm =>
        {
            // Job has no public constructor and its private one applies creation
            // defaults; materialize an empty instance and let the driver hydrate
            // every member through the private setters instead.
            cm.SetCreator(() => (Job)RuntimeHelpers.GetUninitializedObject(typeof(Job)));

            cm.MapIdProperty(j => j.Id)
                .SetSerializer(new GuidSerializer(GuidRepresentation.Standard));
            cm.MapProperty(j => j.Type).SetElementName("type");
            cm.MapProperty(j => j.Payload).SetElementName("payload");
            cm.MapProperty(j => j.Status)
                .SetElementName("status")
                .SetSerializer(new EnumSerializer<JobStatus>(BsonType.String));
            cm.MapProperty(j => j.Attempts).SetElementName("attempts");
            cm.MapProperty(j => j.MaxAttempts).SetElementName("maxAttempts");
            cm.MapProperty(j => j.LastError).SetElementName("lastError");
            cm.MapProperty(j => j.CreatedAt)
                .SetElementName("createdAt")
                .SetSerializer(new DateTimeSerializer(DateTimeKind.Utc));
            cm.MapProperty(j => j.UpdatedAt)
                .SetElementName("updatedAt")
                .SetSerializer(new DateTimeSerializer(DateTimeKind.Utc));

            cm.SetIgnoreExtraElements(true);
        });
    }
}
