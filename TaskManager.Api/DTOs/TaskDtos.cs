using System.ComponentModel.DataAnnotations;

namespace TaskManager.Api.DTOs;

public sealed class SaveTaskDto
{
    [Range(1, int.MaxValue)] public int ProjectId { get; set; }
    [Required, MaxLength(150)] public string Title { get; set; } = string.Empty;
    [Required] public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "To Do";
    public string Priority { get; set; } = "Medium";
    [Required] public DateTime Deadline { get; set; }
    public int? AssigneeId { get; set; }
    [Range(0, 100000)] public decimal? EstimatedHours { get; set; }
    public List<CreateSubTaskDto> SubTasks { get; set; } = [];
}

public class CreateSubTaskDto
{
    public int? Id { get; set; }
    [Required, MaxLength(255)] public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int? AssigneeId { get; set; }
    public DateTime? Deadline { get; set; }
    [Range(0, 100000)] public decimal? EstimatedHours { get; set; }
}

public sealed class UpdateSubTaskDto : CreateSubTaskDto
{
}

public sealed class UpdateTaskStatusDto
{
    [Required] public string Status { get; set; } = string.Empty;
}

public sealed class UpdateSubTaskStatusDto
{
    [Required] public string Status { get; set; } = string.Empty;
}

public sealed record SubTaskDto(
    int Id,
    string Title,
    string Description,
    string Status,
    DateTime? Deadline,
    decimal? EstimatedHours,
    int? AssigneeId,
    string? AssigneeName,
    string? AssigneeAvatarUrl);

public sealed record TaskCardDto(
    int Id,
    int ProjectId,
    string Title,
    string Description,
    string Status,
    string Priority,
    DateTime Deadline,
    decimal? EstimatedHours,
    int? AssigneeId,
    string? AssigneeName,
    string? AssigneeAvatarUrl,
    IReadOnlyList<SubTaskDto> SubTasks);
