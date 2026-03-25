using HelsiTask.Core.Entities;
using HelsiTask.Core.Exceptions;
using HelsiTask.Core.Models;
using HelsiTask.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace HelsiTask.Core.Services;

public class TaskListService(
    ITaskListRepository taskListRepo,
    ITaskListShareRepository shareRepo,
    ILogger<TaskListService> logger) : ITaskListService
{
    public async Task<TaskListResponse> CreateAsync(Guid userId, string name)
    {
        ValidateUserId(userId);
        name = ValidateAndNormalizeName(name);

        var entity = new TaskListEntity
        {
            Id = Guid.NewGuid(),
            Name = name,
            OwnerId = userId,
            SharedWithUserIds = []
        };

        await taskListRepo.CreateAsync(entity);
        logger.LogInformation("Task list {TaskListId} created by {UserId}", entity.Id, userId);
        return MapToResponse(entity);
    }

    public async Task<TaskListResponse> UpdateAsync(Guid userId, Guid id, string name)
    {
        ValidateUserId(userId);
        name = ValidateAndNormalizeName(name);

        var entity = await GetOrThrowAsync(id);
        await ThrowIfNoAccessAsync(entity, userId);

        entity.Name = name;

        await taskListRepo.UpdateAsync(entity);
        logger.LogInformation("Task list {TaskListId} updated by {UserId}", entity.Id, userId);
        return MapToResponse(entity);
    }

    public async Task DeleteAsync(Guid userId, Guid id)
    {
        ValidateUserId(userId);
        var entity = await GetOrThrowAsync(id);

        if (entity.OwnerId != userId)
        {
            logger.LogWarning("Delete denied for task list {TaskListId}. User {UserId} is not the owner {OwnerId}", id, userId, entity.OwnerId);
            throw new ForbiddenException("Only the owner can delete a task list.");
        }

        await shareRepo.DeleteByTaskListIdAsync(id);
        await taskListRepo.DeleteAsync(id);
        logger.LogInformation("Task list {TaskListId} deleted by owner {UserId}", id, userId);
    }

    public async Task<TaskListResponse> GetByIdAsync(Guid userId, Guid id)
    {
        ValidateUserId(userId);
        var entity = await GetOrThrowAsync(id);
        await ThrowIfNoAccessAsync(entity, userId);
        logger.LogDebug("Task list {TaskListId} retrieved by {UserId}", id, userId);
        return MapToResponse(entity);
    }

    public async Task<PagedResult<TaskListSummaryResponse>> GetListAsync(Guid userId, int pageNumber, int pageSize)
    {
        ValidateUserId(userId);
        ValidatePaging(pageNumber, pageSize);

        var pageIndex = pageNumber - 1;
        var (items, totalCount) = await taskListRepo.GetPagedByUserAsync(userId, pageIndex, pageSize);
        logger.LogInformation(
            "Task list page retrieved by {UserId}. PageNumber: {PageNumber}, PageSize: {PageSize}, TotalCount: {TotalCount}",
            userId,
            pageNumber,
            pageSize,
            totalCount);

        return new PagedResult<TaskListSummaryResponse>
        {
            Items = items.Select(x => new TaskListSummaryResponse { Id = x.Id, Name = x.Name }).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<TaskListShareResponse> AddShareAsync(Guid userId, Guid taskListId, Guid shareWithUserId)
    {
        ValidateUserId(userId);
        ValidateSharedUserId(shareWithUserId);

        var entity = await GetOrThrowAsync(taskListId);
        await ThrowIfNoAccessAsync(entity, userId);

        if (await shareRepo.ExistsAsync(taskListId, shareWithUserId))
        {
            logger.LogWarning(
                "Share already exists for task list {TaskListId}. Requested by {UserId} for shared user {SharedUserId}",
                taskListId,
                userId,
                shareWithUserId);
            throw new ConflictException("Task list is already shared with this user.");
        }

        var share = new TaskListShareEntity
        {
            Id = Guid.NewGuid(),
            TaskListId = taskListId,
            SharedWithUserId = shareWithUserId
        };

        entity.SharedWithUserIds.Add(shareWithUserId);
        await taskListRepo.UpdateAsync(entity);
        await shareRepo.CreateAsync(share);
        logger.LogInformation("Task list {TaskListId} shared by {UserId} with {SharedUserId}", taskListId, userId, shareWithUserId);
        return MapToShareResponse(share);
    }

    public async Task<IReadOnlyList<TaskListShareResponse>> GetSharesAsync(Guid userId, Guid taskListId)
    {
        ValidateUserId(userId);
        var entity = await GetOrThrowAsync(taskListId);
        await ThrowIfNoAccessAsync(entity, userId);

        var shares = await shareRepo.GetByTaskListIdAsync(taskListId);
        logger.LogDebug("Shares for task list {TaskListId} retrieved by {UserId}. Count: {ShareCount}", taskListId, userId, shares.Count);
        return shares.Select(MapToShareResponse).ToList();
    }

    public async Task RemoveShareAsync(Guid userId, Guid taskListId, Guid shareWithUserId)
    {
        ValidateUserId(userId);
        ValidateSharedUserId(shareWithUserId);

        var entity = await GetOrThrowAsync(taskListId);
        await ThrowIfNoAccessAsync(entity, userId);

        var share = await shareRepo.GetByTaskListAndUserAsync(taskListId, shareWithUserId);
        if (share is null)
        {
            logger.LogWarning("Share removal failed for task list {TaskListId}. Share for user {SharedUserId} was not found", taskListId, shareWithUserId);
            throw new NotFoundException("Share not found.");
        }

        entity.SharedWithUserIds.RemoveAll(x => x == shareWithUserId);
        await taskListRepo.UpdateAsync(entity);
        await shareRepo.DeleteByTaskListAndUserAsync(taskListId, shareWithUserId);
        logger.LogInformation("Share removed from task list {TaskListId} by {UserId} for shared user {SharedUserId}", taskListId, userId, shareWithUserId);
    }

    private async Task<TaskListEntity> GetOrThrowAsync(Guid id)
    {
        var entity = await taskListRepo.GetByIdAsync(id);
        if (entity is null)
            throw new NotFoundException($"Task list {id} not found.");
        return entity;
    }

    private async Task ThrowIfNoAccessAsync(TaskListEntity entity, Guid userId)
    {
        if (!await CanAccessAsync(entity, userId))
        {
            logger.LogWarning(
                "Access denied to task list {TaskListId} for user {UserId}. Owner: {OwnerId}",
                entity.Id,
                userId,
                entity.OwnerId);
            throw new ForbiddenException("Access denied.");
        }
    }

    private Task<bool> CanAccessAsync(TaskListEntity entity, Guid userId)
    {
        return Task.FromResult(entity.OwnerId == userId || entity.SharedWithUserIds.Contains(userId));
    }

    private static string ValidateAndNormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.");

        var normalizedName = name.Trim();
        if (normalizedName.Length is < 1 or > 255)
            throw new ArgumentException("Name must be between 1 and 255 characters.");

        return normalizedName;
    }

    private static void ValidatePaging(int pageNumber, int pageSize)
    {
        if (pageNumber < 1)
            throw new ArgumentException("PageNumber must be greater than 0.");

        if (pageSize < 1 || pageSize > 100)
            throw new ArgumentException("PageSize must be between 1 and 100.");
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId must not be empty.");
    }

    private static void ValidateSharedUserId(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("Shared user id must not be empty.");
    }

    private static TaskListResponse MapToResponse(TaskListEntity entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        OwnerId = entity.OwnerId,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt
    };

    private static TaskListShareResponse MapToShareResponse(TaskListShareEntity share) => new()
    {
        Id = share.Id,
        TaskListId = share.TaskListId,
        UserId = share.SharedWithUserId,
        CreatedAt = share.CreatedAt,
        UpdatedAt = share.UpdatedAt
    };
}
