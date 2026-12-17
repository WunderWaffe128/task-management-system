using System.ComponentModel.DataAnnotations;

namespace TaskManager.Api.DTOs;

public sealed class UpdateProfileDto
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = string.Empty;

    [StringLength(100)]
    public string? OrganizationName { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Position { get; set; } = string.Empty;

    [Required, StringLength(500, MinimumLength = 2)]
    public string Skills { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string AiModel { get; set; } = "openai/gpt-oss-20b";

    [Required, StringLength(30)]
    public string AiStyle { get; set; } = "Balanced";

    public bool DeadlineNotificationsEnabled { get; set; } = true;

    [Range(1, 168)]
    public int DeadlineReminderHours { get; set; } = 24;
}
