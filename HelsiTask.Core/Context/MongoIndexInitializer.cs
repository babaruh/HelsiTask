using HelsiTask.Core.Entities;
using MongoDB.Driver;

namespace HelsiTask.Core.Context;

public static class MongoIndexInitializer
{
    public static async Task InitializeAsync(MongoDbContext context)
    {
        var taskListsIndex = Builders<TaskListEntity>.IndexKeys.Ascending(x => x.OwnerId);
        await context.TaskLists.Indexes.CreateOneAsync(
            new CreateIndexModel<TaskListEntity>(taskListsIndex));

        var sharedUsersIndex = Builders<TaskListEntity>.IndexKeys.Ascending(x => x.SharedWithUserIds);
        await context.TaskLists.Indexes.CreateOneAsync(
            new CreateIndexModel<TaskListEntity>(sharedUsersIndex));

        var sharesIndex = Builders<TaskListShareEntity>.IndexKeys
            .Ascending(x => x.TaskListId)
            .Ascending(x => x.SharedWithUserId);

        await context.TaskListShares.Indexes.CreateOneAsync(
            new CreateIndexModel<TaskListShareEntity>(
                sharesIndex,
                new CreateIndexOptions { Unique = true }));
    }
}
