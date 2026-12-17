using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace TaskManager.Core.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public int? PositionId { get; set; }
        public Position? Position { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public Role Role { get; set; } = null!;
        public int? OrganizationId { get; set; }
        public Organization? Organization { get; set; }
        public string? Skills { get; set; }
        public string? AvatarPath { get; set; }
        public string AiModel { get; set; } = "openai/gpt-oss-20b";
        public string AiStyle { get; set; } = "Balanced";
        public bool DeadlineNotificationsEnabled { get; set; } = true;
        public int DeadlineReminderHours { get; set; } = 24;
        public ICollection<Project> OwnedProjects { get; set; } = new List<Project>();
        public ICollection<TaskItem> AssignedTasks { get; set; } = new List<TaskItem>();
        public ICollection<TaskItem> CreatedTasks { get; set; } = new List<TaskItem>();
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
        public ICollection<TaskHistory> TaskHistories { get; set; } = new List<TaskHistory>();
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; } = true;
        public ICollection<ProjectMember> ProjectMemberships { get; set; } = new List<ProjectMember>();
        public ICollection<OrganizationApplication> OrganizationApplications { get; set; } = new List<OrganizationApplication>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public ICollection<PasswordResetCode> PasswordResetCodes { get; set; } = new List<PasswordResetCode>();

    }
}
