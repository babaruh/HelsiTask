using System.ComponentModel.DataAnnotations;

namespace HelsiTask.Api.Models.Requests;

public class CreateTaskListRequest
{
    [Required]
    [StringLength(255, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;
}
