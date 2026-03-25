using System.ComponentModel.DataAnnotations;

namespace HelsiTask.Api.Models.Requests;

public class AddShareRequest
{
    [Required]
    public Guid UserId { get; set; }
}
