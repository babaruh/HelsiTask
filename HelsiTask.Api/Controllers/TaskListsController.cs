using HelsiTask.Api.Models.Requests;
using HelsiTask.Api.Models.Responses;
using HelsiTask.Api.CurrentUser;
using HelsiTask.Core.Models;
using HelsiTask.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace HelsiTask.Api.Controllers;

/// <summary>
/// Manages task lists: create, retrieve, update, and delete task lists for the current user.
/// </summary>
[ApiController]
[Route("api/task-lists")]
public class TaskListsController(ITaskListService service, ICurrentUserAccessor currentUser) : ControllerBase
{
    /// <summary>
    /// Creates a new task list owned by the current user.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<TaskListResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateTaskListRequest request)
    {
        var result = await service.CreateAsync(currentUser.UserId, request.Name);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Returns a paged list of task lists accessible to the current user (owned or shared).
    /// </summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<TaskListSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetList(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await service.GetListAsync(currentUser.UserId, pageNumber, pageSize);

        return Ok(new PagedResponse<TaskListSummaryResponse>
        {
            Items = result.Items,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount,
            TotalPages = result.TotalPages
        });
    }

    /// <summary>
    /// Returns a single task list by ID, if the current user has access.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<TaskListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await service.GetByIdAsync(currentUser.UserId, id);
        return Ok(result);
    }

    /// <summary>
    /// Updates the name of a task list, if the current user has access.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<TaskListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTaskListRequest request)
    {
        var result = await service.UpdateAsync(currentUser.UserId, id, request.Name);
        return Ok(result);
    }

    /// <summary>
    /// Deletes a task list. Only the owner can delete.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await service.DeleteAsync(currentUser.UserId, id);
        return NoContent();
    }
}
