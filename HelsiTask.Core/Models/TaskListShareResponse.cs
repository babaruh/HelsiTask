namespace HelsiTask.Core.Models;

public class TaskListShareResponse
{
    public Guid Id { get; set; }
    public Guid TaskListId { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
