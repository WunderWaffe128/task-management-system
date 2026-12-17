using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TaskManager.Api.DTOs;
using TaskManager.Api.Services;
using TaskManager.Infrastructure.Data.Context;

namespace TaskManager.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/ai")]
public sealed class AiController(
    TaskManagerDbContext context,
    IGroqService groq,
    ILogger<AiController> logger) : ControllerBase
{
    [HttpPost("project-suggestion")]
    public async Task<IActionResult> SuggestProject([FromBody] AiSuggestionRequest request, CancellationToken cancellationToken)
    {
        var user = await GetActiveUser(cancellationToken);
        if (user == null) return Unauthorized();
        try
        {
            return Ok(await groq.SuggestProjectAsync(request.Topic.Trim(), user.AiModel, user.AiStyle, cancellationToken));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException)
        {
            logger.LogError(ex, "Ошибка генерации проекта через Groq");
            return StatusCode(503, new { message = "ИИ временно недоступен. Проверьте Groq API key и повторите попытку." });
        }
    }

    [HttpPost("task-suggestion")]
    public async Task<IActionResult> SuggestTask([FromBody] AiSuggestionRequest request, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        var user = await context.Users.FirstOrDefaultAsync(x => x.Id == userId && x.IsActive, cancellationToken);
        if (user?.OrganizationId == null) return BadRequest(new { message = "Пользователь не состоит в организации." });
        if (!request.ProjectId.HasValue || !await context.Projects.AnyAsync(
                x => x.Id == request.ProjectId && x.OrganizationId == user.OrganizationId, cancellationToken))
            return NotFound(new { message = "Проект не найден." });

        var candidates = await context.Users
            .Where(x => x.OrganizationId == user.OrganizationId && x.IsActive)
            .Select(x => new AiCandidate(
                x.Id, x.FullName, x.Skills,
                x.AssignedTasks.Count(t => t.Status != "Done")))
            .ToListAsync(cancellationToken);
        try
        {
            var result = await groq.SuggestTaskAsync(request.Topic.Trim(), candidates, user.AiModel, user.AiStyle, cancellationToken);
            if (result.AssigneeId.HasValue && candidates.All(x => x.Id != result.AssigneeId))
            {
                result.AssigneeId = null;
                result.AssigneeName = null;
            }
            return Ok(result);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException)
        {
            logger.LogError(ex, "Ошибка генерации задачи через Groq");
            return StatusCode(503, new { message = "ИИ временно недоступен. Проверьте Groq API key и повторите попытку." });
        }
    }

    private async Task<TaskManager.Core.Entities.User?> GetActiveUser(CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return null;
        return await context.Users.FirstOrDefaultAsync(x => x.Id == id && x.IsActive, cancellationToken);
    }
}
