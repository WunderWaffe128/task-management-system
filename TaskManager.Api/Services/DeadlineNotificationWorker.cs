using Microsoft.EntityFrameworkCore;
using TaskManager.Core.Entities;
using TaskManager.Infrastructure.Data.Context;

namespace TaskManager.Api.Services;

public sealed class DeadlineNotificationWorker(IServiceScopeFactory scopeFactory, DeadlineClock deadlineClock, ILogger<DeadlineNotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await CreateNotifications(stoppingToken); }
            catch (Exception ex) { logger.LogError(ex, "Не удалось проверить дедлайны"); }
            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }

    private async Task CreateNotifications(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TaskManagerDbContext>();
        var now = DateTime.UtcNow;
        var tasks = await context.Tasks
            .AsNoTracking()
            .Include(x => x.Project)
            .Where(x => x.AssigneeId != null && x.Status != "Done" && x.Assignee!.IsActive && x.Assignee.DeadlineNotificationsEnabled)
            .Select(x => new { x.Id, x.Title, x.Deadline, UserId = x.AssigneeId!.Value, x.Assignee!.DeadlineReminderHours, ProjectTitle = x.Project.Title })
            .ToListAsync(cancellationToken);

        foreach (var task in tasks)
        {
            var dueAtUtc = deadlineClock.DueAtUtc(task.Deadline);
            var kind = dueAtUtc < now ? "Overdue" : dueAtUtc <= now.AddHours(task.DeadlineReminderHours) ? "DueSoon" : null;
            if (kind == null || await context.Notifications.AnyAsync(x => x.UserId == task.UserId && x.TaskId == task.Id && x.Kind == kind, cancellationToken)) continue;
            context.Notifications.Add(new Notification
            {
                UserId = task.UserId,
                TaskId = task.Id,
                Kind = kind,
                Title = kind == "Overdue" ? "Задача просрочена" : "Скоро дедлайн",
                Message = $"{task.ProjectTitle}: {task.Title} — {task.Deadline:dd.MM.yyyy}",
                CreatedAt = now
            });
        }
        await context.SaveChangesAsync(cancellationToken);
    }
}
