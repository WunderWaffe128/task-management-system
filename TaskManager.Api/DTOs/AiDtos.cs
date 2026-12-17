using System.ComponentModel.DataAnnotations;

namespace TaskManager.Api.DTOs;

public sealed class AiSuggestionRequest
{
    [Required, MinLength(3), MaxLength(1000)]
    public string Topic { get; set; } = string.Empty;
    public int? ProjectId { get; set; }
}

public sealed class AiProjectSuggestion
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Planning";
    public string StartDate { get; set; } = string.Empty;
    public string Deadline { get; set; } = string.Empty;
    public string Color { get; set; } = "#6366f1";
    public List<string> Milestones { get; set; } = [];
}

public sealed class AiTaskSuggestion
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "Medium";
    public string Deadline { get; set; } = string.Empty;
    public decimal EstimatedHours { get; set; }
    public int? AssigneeId { get; set; }
    public string? AssigneeName { get; set; }
    public List<AiSubTaskSuggestion> SubTasks { get; set; } = [];
}

public sealed class AiSubTaskSuggestion
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal EstimatedHours { get; set; }
}
