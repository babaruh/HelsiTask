using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HelsiTask.Core.Entities;

public class TaskListEntity : IAuditableEntity
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonElement(nameof(Name))]
    public string Name { get; set; } = string.Empty;

    [BsonElement(nameof(OwnerId))]
    [BsonRepresentation(BsonType.String)]
    public Guid OwnerId { get; set; }

    [BsonElement(nameof(SharedWithUserIds))]
    [BsonRepresentation(BsonType.String)]
    public List<Guid> SharedWithUserIds { get; set; } = [];

    [BsonElement(nameof(CreatedAt))]
    public DateTimeOffset CreatedAt { get; set; }

    [BsonElement(nameof(UpdatedAt))]
    public DateTimeOffset UpdatedAt { get; set; }
}
