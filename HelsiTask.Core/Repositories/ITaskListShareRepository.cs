using HelsiTask.Core.Entities;

namespace HelsiTask.Core.Repositories;

public interface ITaskListShareRepository
{
    Task<IReadOnlyList<TaskListShareEntity>> GetByTaskListIdAsync(Guid taskListId);
    Task<TaskListShareEntity?> GetByTaskListAndUserAsync(Guid taskListId, Guid userId);
    Task<bool> ExistsAsync(Guid taskListId, Guid userId);
    Task CreateAsync(TaskListShareEntity entity);
    Task DeleteByTaskListIdAsync(Guid taskListId);
    Task DeleteByTaskListAndUserAsync(Guid taskListId, Guid userId);
}
