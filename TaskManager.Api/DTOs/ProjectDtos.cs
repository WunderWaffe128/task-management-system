using System.ComponentModel.DataAnnotations;

namespace TaskManager.Api.DTOs;

public sealed class SaveProjectDto
{
    [Required, MaxLength(150)] public string Title { get; set; } = string.Empty;
    [Required] public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Planning";
    public DateTime? StartDate { get; set; }
    public DateTime? Deadline { get; set; }
    [RegularExpression("^#[0-9a-fA-F]{6}$")] public string Color { get; set; } = "#6366f1";
}

public sealed record ProjectListDto(
    int Id,
    string Title,
    string Description,
    string Status,
    DateTime? StartDate,
    DateTime? Deadline,
    string Color,
    int TaskCount);
