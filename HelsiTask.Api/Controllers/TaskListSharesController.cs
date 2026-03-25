using HelsiTask.Api.Models.Requests;
using HelsiTask.Api.CurrentUser;
using HelsiTask.Core.Models;
using HelsiTask.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace HelsiTask.Api.Controllers;

/// <summary>
/// Manages sharing of task lists with other users.
/// </summary>
[ApiController]
[Route("api/task-lists/{taskListId:guid}/shares")]
public class TaskListSharesController(ITaskListService service, ICurrentUserAccessor currentUser) : ControllerBase
{
    /// <summary>
    /// Shares a task list with another user.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<TaskListShareResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddShare(
        Guid taskListId,
        [FromBody] AddShareRequest request)
    {
        var result = await service.AddShareAsync(currentUser.UserId, taskListId, request.UserId);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Returns all shares for a task list.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TaskListShareResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetShares(
        Guid taskListId)
    {
        var result = await service.GetSharesAsync(currentUser.UserId, taskListId);
        return Ok(result);
    }

    /// <summary>
    /// Removes a share from a task list for a specific user.
    /// </summary>
    [HttpDelete("{shareUserId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveShare(
        Guid taskListId,
        Guid shareUserId)
    {
        await service.RemoveShareAsync(currentUser.UserId, taskListId, shareUserId);
        return NoContent();
    }
}
