using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HelsiTask.Core.Entities;

public class TaskListShareEntity : IAuditableEntity
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonElement(nameof(TaskListId))]
    [BsonRepresentation(BsonType.String)]
    public Guid TaskListId { get; set; }

    [BsonElement(nameof(SharedWithUserId))]
    [BsonRepresentation(BsonType.String)]
    public Guid SharedWithUserId { get; set; }

    [BsonElement(nameof(CreatedAt))]
    public DateTimeOffset CreatedAt { get; set; }

    [BsonElement(nameof(UpdatedAt))]
    public DateTimeOffset UpdatedAt { get; set; }
}
