using HelsiTask.Core.Context;
using HelsiTask.Core.Entities;
using MongoDB.Driver;

namespace HelsiTask.Core.Repositories;

public class MongoTaskListShareRepository(MongoDbContext context) : ITaskListShareRepository
{
    private static readonly TimeProvider _timeProvider = TimeProvider.System;

    public async Task<IReadOnlyList<TaskListShareEntity>> GetByTaskListIdAsync(Guid taskListId)
    {
        return await context.TaskListShares.Find(x => x.TaskListId == taskListId).ToListAsync();
    }

    public async Task<TaskListShareEntity?> GetByTaskListAndUserAsync(Guid taskListId, Guid userId)
    {
        return await context.TaskListShares
            .Find(x => x.TaskListId == taskListId && x.SharedWithUserId == userId)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> ExistsAsync(Guid taskListId, Guid userId)
    {
        return await context.TaskListShares
            .Find(x => x.TaskListId == taskListId && x.SharedWithUserId == userId)
            .AnyAsync();
    }

    public async Task CreateAsync(TaskListShareEntity entity)
    {
        ApplyCreationAudit(entity);
        await context.TaskListShares.InsertOneAsync(entity);
    }

    public async Task DeleteByTaskListIdAsync(Guid taskListId)
    {
        await context.TaskListShares.DeleteManyAsync(x => x.TaskListId == taskListId);
    }

    public async Task DeleteByTaskListAndUserAsync(Guid taskListId, Guid userId)
    {
        await context.TaskListShares.DeleteOneAsync(
            x => x.TaskListId == taskListId && x.SharedWithUserId == userId);
    }

    private static void ApplyCreationAudit(IAuditableEntity entity)
    {
        var now = _timeProvider.GetUtcNow();

        if (entity.CreatedAt == DateTimeOffset.MinValue)
            entity.CreatedAt = now;

        entity.UpdatedAt = entity.UpdatedAt == DateTimeOffset.MinValue ? entity.CreatedAt : now;
    }
}
