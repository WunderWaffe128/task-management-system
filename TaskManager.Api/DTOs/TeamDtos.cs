using System.ComponentModel.DataAnnotations;

namespace TaskManager.Api.DTOs;

public sealed class UpdateTeamMemberDto
{
    [Required]
    public string Role { get; set; } = "Developer";
}

public sealed class ReviewApplicationDto
{
    [Required]
    public string Role { get; set; } = "Developer";
}
