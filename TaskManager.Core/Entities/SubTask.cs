using System;
using System.Collections.Generic;
using System.Text;

namespace TaskManager.Core.Entities
{
    public class SubTask
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public TaskItem Task { get; set; } = null!;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int? AssigneeId { get; set; }
        public User? Assignee { get; set; }
        public string Status { get; set; } = "To Do";
        public DateTime? Deadline { get; set; }
        public decimal? EstimatedHours { get; set; }
    }
}
