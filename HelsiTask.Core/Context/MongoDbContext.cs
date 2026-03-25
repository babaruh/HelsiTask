using HelsiTask.Core.Entities;
using MongoDB.Driver;

namespace HelsiTask.Core.Context;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;
    public const string TaskListsCollectionName = nameof(TaskLists);
    public const string TaskListSharesCollectionName = nameof(TaskListShares);

    public MongoDbContext(MongoDbSettings settings)
    {
        var client = new MongoClient(settings.ConnectionString);
        _database = client.GetDatabase(settings.DatabaseName);
    }

    public IMongoDatabase Database => _database;

    public IMongoCollection<TaskListEntity> TaskLists =>
        _database.GetCollection<TaskListEntity>(TaskListsCollectionName);

    public IMongoCollection<TaskListShareEntity> TaskListShares =>
        _database.GetCollection<TaskListShareEntity>(TaskListSharesCollectionName);
}
