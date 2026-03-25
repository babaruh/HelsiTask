using HelsiTask.Core.Entities;

namespace HelsiTask.Core.Repositories;

public interface ITaskListRepository
{
    Task<TaskListEntity?> GetByIdAsync(Guid id);
    Task<(IReadOnlyList<TaskListEntity> Items, long TotalCount)> GetPagedByUserAsync(Guid userId, int pageIndex, int pageSize);
    Task CreateAsync(TaskListEntity entity);
    Task UpdateAsync(TaskListEntity entity);
    Task DeleteAsync(Guid id);
}
