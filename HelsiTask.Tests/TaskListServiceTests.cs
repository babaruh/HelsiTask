using HelsiTask.Core.Entities;
using HelsiTask.Core.Exceptions;
using HelsiTask.Core.Repositories;
using HelsiTask.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace HelsiTask.Tests;

public class TaskListServiceTests
{
    [Fact]
    public async Task CreateAsync_TrimsName()
    {
        var taskListRepo = Substitute.For<ITaskListRepository>();
        var shareRepo = Substitute.For<ITaskListShareRepository>();
        var service = new TaskListService(taskListRepo, shareRepo, NullLogger<TaskListService>.Instance);

        var result = await service.CreateAsync(Guid.NewGuid(), "  Inbox  ");

        Assert.Equal("Inbox", result.Name);
        await taskListRepo.Received(1).CreateAsync(Arg.Is<TaskListEntity>(x =>
            x.Name == "Inbox" &&
            x.CreatedAt == DateTimeOffset.MinValue &&
            x.UpdatedAt == DateTimeOffset.MinValue));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task CreateAsync_RejectsEmptyOrWhitespaceNames(string name)
    {
        var service = new TaskListService(
            Substitute.For<ITaskListRepository>(),
            Substitute.For<ITaskListShareRepository>(),
            NullLogger<TaskListService>.Instance);

        var error = await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(Guid.NewGuid(), name));

        Assert.Equal("Name is required.", error.Message);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetListAsync_RejectsInvalidPaging(int pageNumber, int pageSize)
    {
        var service = new TaskListService(
            Substitute.For<ITaskListRepository>(),
            Substitute.For<ITaskListShareRepository>(),
            NullLogger<TaskListService>.Instance);

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetListAsync(Guid.NewGuid(), pageNumber, pageSize));
    }

    [Fact]
    public async Task GetListAsync_ReturnsNewestFirst()
    {
        var userId = Guid.NewGuid();
        var older = new TaskListEntity
        {
            Id = Guid.NewGuid(),
            Name = "Older",
            OwnerId = userId,
            SharedWithUserIds = [],
            CreatedAt = DateTimeOffset.UtcNow.AddHours(-1),
            UpdatedAt = DateTimeOffset.UtcNow.AddHours(-1)
        };
        var newer = new TaskListEntity
        {
            Id = Guid.NewGuid(),
            Name = "Newer",
            OwnerId = userId,
            SharedWithUserIds = [],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var taskListRepo = Substitute.For<ITaskListRepository>();
        taskListRepo
            .GetPagedByUserAsync(userId, 0, 20)
            .Returns(((IReadOnlyList<TaskListEntity>)[newer, older], 2L));

        var service = new TaskListService(
            taskListRepo,
            Substitute.For<ITaskListShareRepository>(),
            NullLogger<TaskListService>.Instance);

        var result = await service.GetListAsync(userId, 1, 20);

        Assert.Collection(result.Items,
            item => Assert.Equal(newer.Id, item.Id),
            item => Assert.Equal(older.Id, item.Id));
    }

    [Fact]
    public async Task DeleteAsync_RemovesRelatedShares()
    {
        var ownerId = Guid.NewGuid();
        var taskListId = Guid.NewGuid();
        var taskListRepo = Substitute.For<ITaskListRepository>();
        taskListRepo.GetByIdAsync(taskListId).Returns(new TaskListEntity
        {
            Id = taskListId,
            Name = "List",
            OwnerId = ownerId,
            SharedWithUserIds = [],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        var shareRepo = Substitute.For<ITaskListShareRepository>();
        var service = new TaskListService(taskListRepo, shareRepo, NullLogger<TaskListService>.Instance);

        await service.DeleteAsync(ownerId, taskListId);

        await shareRepo.Received(1).DeleteByTaskListIdAsync(taskListId);
        await taskListRepo.Received(1).DeleteAsync(taskListId);
    }

    [Fact]
    public async Task DeleteAsync_RejectsNonOwner()
    {
        var ownerId = Guid.NewGuid();
        var taskListId = Guid.NewGuid();
        var taskListRepo = Substitute.For<ITaskListRepository>();
        taskListRepo.GetByIdAsync(taskListId).Returns(new TaskListEntity
        {
            Id = taskListId,
            Name = "List",
            OwnerId = ownerId,
            SharedWithUserIds = [],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        var service = new TaskListService(
            taskListRepo,
            Substitute.For<ITaskListShareRepository>(),
            NullLogger<TaskListService>.Instance);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteAsync(Guid.NewGuid(), taskListId));
    }

    [Fact]
    public async Task SharedUser_CanManageShares()
    {
        var ownerId = Guid.NewGuid();
        var sharedUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        var taskListId = Guid.NewGuid();
        var taskListRepo = Substitute.For<ITaskListRepository>();
        taskListRepo.GetByIdAsync(taskListId).Returns(new TaskListEntity
        {
            Id = taskListId,
            Name = "List",
            OwnerId = ownerId,
            SharedWithUserIds = [sharedUserId],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        var expectedShare = new TaskListShareEntity
        {
            Id = Guid.NewGuid(),
            TaskListId = taskListId,
            SharedWithUserId = targetUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        var shareRepo = Substitute.For<ITaskListShareRepository>();
        shareRepo.ExistsAsync(taskListId, targetUserId).Returns(false);
        shareRepo
            .GetByTaskListIdAsync(taskListId)
            .Returns([expectedShare]);

        var service = new TaskListService(taskListRepo, shareRepo, NullLogger<TaskListService>.Instance);

        var added = await service.AddShareAsync(sharedUserId, taskListId, targetUserId);
        var shares = await service.GetSharesAsync(sharedUserId, taskListId);

        Assert.Equal(taskListId, added.TaskListId);
        Assert.Contains(shares, x => x.UserId == targetUserId);
        await taskListRepo.Received(1).UpdateAsync(Arg.Is<TaskListEntity>(x =>
            x.Id == taskListId && x.SharedWithUserIds.Contains(targetUserId)));
        await shareRepo.Received(1).CreateAsync(Arg.Is<TaskListShareEntity>(x =>
            x.TaskListId == taskListId && x.SharedWithUserId == targetUserId));
    }

    [Fact]
    public async Task AddShare_RejectsEmptySharedUserId()
    {
        var ownerId = Guid.NewGuid();
        var taskListId = Guid.NewGuid();
        var taskListRepo = Substitute.For<ITaskListRepository>();
        taskListRepo.GetByIdAsync(taskListId).Returns(new TaskListEntity
        {
            Id = taskListId,
            Name = "List",
            OwnerId = ownerId,
            SharedWithUserIds = [],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        var service = new TaskListService(
            taskListRepo,
            Substitute.For<ITaskListShareRepository>(),
            NullLogger<TaskListService>.Instance);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AddShareAsync(ownerId, taskListId, Guid.Empty));
    }

    [Fact]
    public async Task RemoveShare_RemovesAccess()
    {
        var ownerId = Guid.NewGuid();
        var sharedUserId = Guid.NewGuid();
        var taskListId = Guid.NewGuid();
        var entity = new TaskListEntity
        {
            Id = taskListId,
            Name = "List",
            OwnerId = ownerId,
            SharedWithUserIds = [sharedUserId],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var taskListRepo = Substitute.For<ITaskListRepository>();
        taskListRepo.GetByIdAsync(taskListId).Returns(entity);

        var shareRepo = Substitute.For<ITaskListShareRepository>();
        shareRepo.GetByTaskListAndUserAsync(taskListId, sharedUserId).Returns(new TaskListShareEntity
        {
            Id = Guid.NewGuid(),
            TaskListId = taskListId,
            SharedWithUserId = sharedUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });

        var service = new TaskListService(taskListRepo, shareRepo, NullLogger<TaskListService>.Instance);

        await service.RemoveShareAsync(ownerId, taskListId, sharedUserId);

        Assert.DoesNotContain(sharedUserId, entity.SharedWithUserIds);
        await taskListRepo.Received(1).UpdateAsync(Arg.Is<TaskListEntity>(x =>
            x.Id == taskListId && !x.SharedWithUserIds.Contains(sharedUserId)));
        await shareRepo.Received(1).DeleteByTaskListAndUserAsync(taskListId, sharedUserId);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetByIdAsync(sharedUserId, taskListId));
    }

    [Fact]
    public async Task AddShare_RejectsDuplicateShare()
    {
        var ownerId = Guid.NewGuid();
        var sharedUserId = Guid.NewGuid();
        var taskListId = Guid.NewGuid();
        var taskListRepo = Substitute.For<ITaskListRepository>();
        taskListRepo.GetByIdAsync(taskListId).Returns(new TaskListEntity
        {
            Id = taskListId,
            Name = "List",
            OwnerId = ownerId,
            SharedWithUserIds = [sharedUserId],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });

        var shareRepo = Substitute.For<ITaskListShareRepository>();
        shareRepo.ExistsAsync(taskListId, sharedUserId).Returns(true);

        var service = new TaskListService(taskListRepo, shareRepo, NullLogger<TaskListService>.Instance);

        await Assert.ThrowsAsync<ConflictException>(() => service.AddShareAsync(ownerId, taskListId, sharedUserId));
    }

    [Fact]
    public async Task SharedUser_CanUpdate_And_Stranger_Cannot()
    {
        var ownerId = Guid.NewGuid();
        var sharedUserId = Guid.NewGuid();
        var strangerUserId = Guid.NewGuid();
        var taskListId = Guid.NewGuid();
        var entity = new TaskListEntity
        {
            Id = taskListId,
            Name = "List",
            OwnerId = ownerId,
            SharedWithUserIds = [sharedUserId],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var taskListRepo = Substitute.For<ITaskListRepository>();
        taskListRepo.GetByIdAsync(taskListId).Returns(entity);

        var service = new TaskListService(
            taskListRepo,
            Substitute.For<ITaskListShareRepository>(),
            NullLogger<TaskListService>.Instance);

        var updated = await service.UpdateAsync(sharedUserId, taskListId, "Updated By Shared User");

        Assert.Equal("Updated By Shared User", updated.Name);
        await taskListRepo.Received(1).UpdateAsync(Arg.Is<TaskListEntity>(x =>
            x.Id == taskListId && x.Name == "Updated By Shared User"));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateAsync(strangerUserId, taskListId, "Should Fail"));
    }
}
