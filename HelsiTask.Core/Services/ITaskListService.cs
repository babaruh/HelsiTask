using HelsiTask.Core.Models;

namespace HelsiTask.Core.Services;

public interface ITaskListService
{
    Task<TaskListResponse> CreateAsync(Guid userId, string name);
    Task<TaskListResponse> UpdateAsync(Guid userId, Guid id, string name);
    Task DeleteAsync(Guid userId, Guid id);
    Task<TaskListResponse> GetByIdAsync(Guid userId, Guid id);
    Task<PagedResult<TaskListSummaryResponse>> GetListAsync(Guid userId, int pageNumber, int pageSize);
    Task<TaskListShareResponse> AddShareAsync(Guid userId, Guid taskListId, Guid shareWithUserId);
    Task<IReadOnlyList<TaskListShareResponse>> GetSharesAsync(Guid userId, Guid taskListId);
    Task RemoveShareAsync(Guid userId, Guid taskListId, Guid shareWithUserId);
}
