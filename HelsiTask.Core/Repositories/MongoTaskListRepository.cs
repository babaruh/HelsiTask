using HelsiTask.Core.Context;
using HelsiTask.Core.Entities;
using MongoDB.Driver;

namespace HelsiTask.Core.Repositories;

public class MongoTaskListRepository(MongoDbContext context) : ITaskListRepository
{
    private static readonly TimeProvider _timeProvider = TimeProvider.System;

    public async Task<TaskListEntity?> GetByIdAsync(Guid id)
    {
        return await context.TaskLists.Find(x => x.Id == id).FirstOrDefaultAsync();
    }

    public async Task<(IReadOnlyList<TaskListEntity> Items, long TotalCount)> GetPagedByUserAsync(Guid userId, int pageIndex, int pageSize)
    {
        var filter = Builders<TaskListEntity>.Filter.Or(
            Builders<TaskListEntity>.Filter.Eq(x => x.OwnerId, userId),
            Builders<TaskListEntity>.Filter.AnyEq(x => x.SharedWithUserIds, userId));
        var totalCount = await context.TaskLists.CountDocumentsAsync(filter);
        var items = await context.TaskLists
            .Find(filter)
            .SortByDescending(x => x.CreatedAt)
            .Skip(pageIndex * pageSize)
            .Limit(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task CreateAsync(TaskListEntity entity)
    {
        ApplyCreationAudit(entity);
        await context.TaskLists.InsertOneAsync(entity);
    }

    public async Task UpdateAsync(TaskListEntity entity)
    {
        ApplyUpdateAudit(entity);
        await context.TaskLists.ReplaceOneAsync(x => x.Id == entity.Id, entity);
    }

    public async Task DeleteAsync(Guid id)
    {
        await context.TaskLists.DeleteOneAsync(x => x.Id == id);
    }

    private static void ApplyCreationAudit(IAuditableEntity entity)
    {
        var now = _timeProvider.GetUtcNow();

        if (entity.CreatedAt == DateTimeOffset.MinValue)
            entity.CreatedAt = now;

        entity.UpdatedAt = entity.UpdatedAt == DateTimeOffset.MinValue ? entity.CreatedAt : now;
    }

    private static void ApplyUpdateAudit(IAuditableEntity entity)
    {
        var now = _timeProvider.GetUtcNow();

        if (entity.CreatedAt == DateTimeOffset.MinValue)
            entity.CreatedAt = now;

        entity.UpdatedAt = now;
    }
}
