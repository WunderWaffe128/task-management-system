using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManager.Api.DTOs;
using TaskManager.Api.Services;
using TaskManager.Core.Entities;
using TaskManager.Infrastructure.Data.Context;

namespace TaskManager.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class TasksController(
    TaskManagerDbContext context,
    IEmailSender emailSender,
    DeadlineClock deadlineClock,
    ILogger<TasksController> logger) : ControllerBase
{
    private static readonly string[] Statuses = ["To Do", "In Progress", "Done"];
    private static readonly string[] Priorities = ["Low", "Medium", "High", "Critical"];

    [HttpGet]
    public async Task<IActionResult> GetTasks([FromQuery] int projectId)
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        if (!await context.Projects.AnyAsync(x => x.Id == projectId && x.OrganizationId == user.OrganizationId))
            return NotFound();

        var tasks = await context.Tasks
            .Where(x => x.ProjectId == projectId)
            .OrderBy(x => x.Deadline)
            .Select(x => new TaskCardDto(
                x.Id, x.ProjectId, x.Title, x.Description, x.Status, x.Priority, x.Deadline,
                x.EstimatedHours, x.AssigneeId, x.Assignee == null ? null : x.Assignee.FullName,
                x.Assignee == null ? null : x.Assignee.AvatarPath,
                x.SubTasks.OrderBy(s => s.Id).Select(s => new SubTaskDto(
                    s.Id, s.Title, s.Description, s.Status, s.Deadline, s.EstimatedHours,
                    s.AssigneeId, s.Assignee == null ? null : s.Assignee.FullName,
                    s.Assignee == null ? null : s.Assignee.AvatarPath)).ToList()))
            .ToListAsync();
        return Ok(tasks);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTask([FromBody] SaveTaskDto dto)
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        if (!RoleAccess.CanManageWork(user)) return Forbid();

        var project = await context.Projects.FirstOrDefaultAsync(x => x.Id == dto.ProjectId && x.OrganizationId == user.OrganizationId);
        if (project == null) return NotFound(new { message = "Проект не найден." });
        var validation = await ValidateTask(dto, user.OrganizationId.Value);
        if (validation != null) return validation;

        var task = new TaskItem
        {
            ProjectId = project.Id,
            AuthorId = user.Id,
            AssigneeId = dto.AssigneeId,
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Status = dto.Status,
            Priority = dto.Priority,
            Deadline = deadlineClock.NormalizeDate(dto.Deadline),
            EstimatedHours = dto.EstimatedHours
        };
        foreach (var item in dto.SubTasks.Where(x => !string.IsNullOrWhiteSpace(x.Title)))
            task.SubTasks.Add(CreateSubTask(item, dto.AssigneeId, task.Deadline));

        context.Tasks.Add(task);
        context.TaskHistories.Add(new TaskHistory
        {
            Task = task,
            UserId = user.Id,
            ActionText = "Задача создана",
            ChangedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var emailSent = await NotifyAssignee(task, project.Title);
        return CreatedAtAction(nameof(GetTasks), new { projectId = project.Id }, new { task.Id, emailNotificationSent = emailSent });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTask(int id, [FromBody] SaveTaskDto dto)
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        if (!RoleAccess.CanManageWork(user)) return Forbid();

        var task = await context.Tasks.Include(x => x.Project).Include(x => x.SubTasks)
            .FirstOrDefaultAsync(x => x.Id == id && x.Project.OrganizationId == user.OrganizationId);
        if (task == null) return NotFound();
        if (dto.ProjectId != task.ProjectId)
            return BadRequest(new { message = "Перемещение задачи в другой проект не поддерживается." });
        var validation = await ValidateTask(dto, user.OrganizationId.Value);
        if (validation != null) return validation;

        var oldAssigneeId = task.AssigneeId;
        task.Title = dto.Title.Trim();
        task.Description = dto.Description.Trim();
        task.Status = dto.Status;
        task.Priority = dto.Priority;
        task.Deadline = deadlineClock.NormalizeDate(dto.Deadline);
        task.AssigneeId = dto.AssigneeId;
        task.EstimatedHours = dto.EstimatedHours;

        var existing = task.SubTasks.ToDictionary(x => x.Id);
        var retainedIds = new HashSet<int>();
        foreach (var item in dto.SubTasks.Where(x => !string.IsNullOrWhiteSpace(x.Title)))
        {
            if (item.Id.HasValue)
            {
                if (!existing.TryGetValue(item.Id.Value, out var subTask))
                    return BadRequest(new { message = "Одна из подзадач не относится к этой задаче." });
                retainedIds.Add(subTask.Id);
                ApplySubTask(subTask, item, dto.AssigneeId, task.Deadline);
            }
            else
            {
                task.SubTasks.Add(CreateSubTask(item, dto.AssigneeId, task.Deadline));
            }
        }
        context.SubTasks.RemoveRange(task.SubTasks.Where(x => x.Id != 0 && !retainedIds.Contains(x.Id)).ToList());
        context.TaskHistories.Add(new TaskHistory
        {
            TaskId = task.Id,
            UserId = user.Id,
            ActionText = "Задача и подзадачи изменены",
            ChangedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var emailSent = false;
        if (task.AssigneeId.HasValue && task.AssigneeId != oldAssigneeId)
            emailSent = await NotifyAssignee(task, task.Project.Title);
        return Ok(new { emailNotificationSent = emailSent });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        if (!RoleAccess.CanManageWork(user)) return Forbid();
        var task = await context.Tasks.Include(x => x.Project)
            .FirstOrDefaultAsync(x => x.Id == id && x.Project.OrganizationId == user.OrganizationId);
        if (task == null) return NotFound();

        context.Notifications.RemoveRange(await context.Notifications.Where(x => x.TaskId == task.Id).ToListAsync());
        context.Tasks.Remove(task);
        await context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateTaskStatusDto dto)
    {
        if (!Statuses.Contains(dto.Status)) return BadRequest(new { message = "Неизвестный статус." });
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        var task = await context.Tasks.Include(x => x.Project)
            .FirstOrDefaultAsync(x => x.Id == id && x.Project.OrganizationId == user.OrganizationId);
        if (task == null) return NotFound();
        if (!RoleAccess.CanManageWork(user) && task.AssigneeId != user.Id) return Forbid();

        var old = task.Status;
        task.Status = dto.Status;
        context.TaskHistories.Add(new TaskHistory
        {
            TaskId = task.Id,
            UserId = user.Id,
            ActionText = $"Статус изменён: {old} → {dto.Status}",
            ChangedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{taskId:int}/subtasks")]
    public async Task<IActionResult> AddSubTask(int taskId, [FromBody] CreateSubTaskDto dto)
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        if (!RoleAccess.CanManageWork(user)) return Forbid();
        var task = await context.Tasks.Include(x => x.Project)
            .FirstOrDefaultAsync(x => x.Id == taskId && x.Project.OrganizationId == user.OrganizationId);
        if (task == null) return NotFound();
        var error = await ValidateSubTask(dto, user.OrganizationId.Value, task.Deadline);
        if (error != null) return error;

        var subTask = CreateSubTask(dto, task.AssigneeId, task.Deadline);
        subTask.TaskId = task.Id;
        context.SubTasks.Add(subTask);
        await context.SaveChangesAsync();
        return Ok(new { subTask.Id });
    }

    [HttpPut("subtasks/{id:int}")]
    public async Task<IActionResult> UpdateSubTask(int id, [FromBody] UpdateSubTaskDto dto)
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        if (!RoleAccess.CanManageWork(user)) return Forbid();
        var subTask = await context.SubTasks.Include(x => x.Task).ThenInclude(x => x.Project)
            .FirstOrDefaultAsync(x => x.Id == id && x.Task.Project.OrganizationId == user.OrganizationId);
        if (subTask == null) return NotFound();
        var error = await ValidateSubTask(dto, user.OrganizationId.Value, subTask.Task.Deadline);
        if (error != null) return error;
        ApplySubTask(subTask, dto, subTask.Task.AssigneeId, subTask.Task.Deadline);
        await context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("subtasks/{id:int}")]
    public async Task<IActionResult> DeleteSubTask(int id)
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        if (!RoleAccess.CanManageWork(user)) return Forbid();
        var subTask = await context.SubTasks.Include(x => x.Task).ThenInclude(x => x.Project)
            .FirstOrDefaultAsync(x => x.Id == id && x.Task.Project.OrganizationId == user.OrganizationId);
        if (subTask == null) return NotFound();
        context.SubTasks.Remove(subTask);
        await context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("subtasks/{id:int}/status")]
    public async Task<IActionResult> UpdateSubTaskStatus(int id, [FromBody] UpdateSubTaskStatusDto dto)
    {
        if (!Statuses.Contains(dto.Status)) return BadRequest(new { message = "Неизвестный статус." });
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        var subTask = await context.SubTasks.Include(x => x.Task).ThenInclude(x => x.Project)
            .FirstOrDefaultAsync(x => x.Id == id && x.Task.Project.OrganizationId == user.OrganizationId);
        if (subTask == null) return NotFound();
        var assignedToUser = subTask.AssigneeId == user.Id || (subTask.AssigneeId == null && subTask.Task.AssigneeId == user.Id);
        if (!RoleAccess.CanManageWork(user) && !assignedToUser) return Forbid();
        subTask.Status = dto.Status;
        await context.SaveChangesAsync();
        return NoContent();
    }

    private async Task<IActionResult?> ValidateTask(SaveTaskDto dto, int organizationId)
    {
        if (!Statuses.Contains(dto.Status) || !Priorities.Contains(dto.Priority))
            return BadRequest(new { message = "Неизвестный статус или приоритет." });
        if (DateOnly.FromDateTime(dto.Deadline) < deadlineClock.Today)
            return BadRequest(new { message = "Срок задачи не может быть в прошлом." });
        var assignees = dto.SubTasks.Select(x => x.AssigneeId).Append(dto.AssigneeId).Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToList();
        if (assignees.Count > 0)
        {
            var validCount = await context.Users.CountAsync(x => assignees.Contains(x.Id) && x.OrganizationId == organizationId && x.IsActive);
            if (validCount != assignees.Count) return BadRequest(new { message = "Исполнитель задачи или подзадачи не состоит в организации." });
        }
        foreach (var item in dto.SubTasks)
        {
            var error = ValidateSubTaskDates(item, dto.Deadline);
            if (error != null) return error;
        }
        return null;
    }

    private async Task<IActionResult?> ValidateSubTask(CreateSubTaskDto dto, int organizationId, DateTime taskDeadline)
    {
        if (dto.AssigneeId.HasValue && !await IsOrganizationMember(dto.AssigneeId.Value, organizationId))
            return BadRequest(new { message = "Исполнитель подзадачи не состоит в организации." });
        return ValidateSubTaskDates(dto, taskDeadline);
    }

    private IActionResult? ValidateSubTaskDates(CreateSubTaskDto dto, DateTime taskDeadline)
    {
        if (dto.Deadline.HasValue && dto.Deadline.Value.Date > taskDeadline.Date)
            return BadRequest(new { message = "Срок подзадачи не может быть позже срока основной задачи." });
        if (dto.Deadline.HasValue && DateOnly.FromDateTime(dto.Deadline.Value) < deadlineClock.Today)
            return BadRequest(new { message = "Срок подзадачи не может быть в прошлом." });
        return null;
    }

    private SubTask CreateSubTask(CreateSubTaskDto item, int? taskAssigneeId, DateTime taskDeadline)
    {
        var result = new SubTask { Status = "To Do" };
        ApplySubTask(result, item, taskAssigneeId, taskDeadline);
        return result;
    }

    private void ApplySubTask(SubTask target, CreateSubTaskDto source, int? taskAssigneeId, DateTime taskDeadline)
    {
        target.Title = source.Title.Trim();
        target.Description = source.Description.Trim();
        target.AssigneeId = source.AssigneeId ?? taskAssigneeId;
        target.Deadline = deadlineClock.NormalizeDate(source.Deadline ?? taskDeadline);
        target.EstimatedHours = source.EstimatedHours;
    }

    private async Task<bool> NotifyAssignee(TaskItem task, string projectTitle)
    {
        if (!task.AssigneeId.HasValue) return false;
        var assignee = await context.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == task.AssigneeId.Value && x.IsActive);
        if (assignee == null) return false;

        var notification = await context.Notifications.FirstOrDefaultAsync(x => x.UserId == assignee.Id && x.TaskId == task.Id && x.Kind == "TaskAssigned");
        if (notification == null)
        {
            context.Notifications.Add(new Notification
            {
                UserId = assignee.Id,
                TaskId = task.Id,
                Kind = "TaskAssigned",
                Title = "Вам назначена новая задача",
                Message = $"{projectTitle}: {task.Title} — до {task.Deadline:dd.MM.yyyy}",
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            notification.Message = $"{projectTitle}: {task.Title} — до {task.Deadline:dd.MM.yyyy}";
            notification.CreatedAt = DateTime.UtcNow;
            notification.IsRead = false;
        }
        await context.SaveChangesAsync();
        try
        {
            await emailSender.SendTaskAssignedAsync(assignee.Email, assignee.FullName, task.Title, projectTitle, task.Deadline, task.Priority);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось отправить письмо о задаче {TaskId} пользователю {UserId}", task.Id, assignee.Id);
            return false;
        }
    }

    private async Task<User?> CurrentUserAsync()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return null;
        return await context.Users.Include(x => x.Role).FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
    }

    private Task<bool> IsOrganizationMember(int userId, int organizationId) =>
        context.Users.AnyAsync(x => x.Id == userId && x.OrganizationId == organizationId && x.IsActive);
}
