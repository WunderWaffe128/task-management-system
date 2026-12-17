using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManager.Api.DTOs;
using TaskManager.Api.Services;
using TaskManager.Infrastructure.Data.Context;

namespace TaskManager.Api.Controllers;

[ApiController, Authorize, Route("api/profile")]
public sealed class ProfileController(TaskManagerDbContext context, EmailNormalizer emailNormalizer, ImageStorage imageStorage) : ControllerBase
{
    private static readonly HashSet<string> Models = ["openai/gpt-oss-20b", "openai/gpt-oss-120b"];
    private static readonly HashSet<string> Styles = ["Concise", "Balanced", "Detailed"];

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var user = await CurrentUser(cancellationToken);
        return user == null ? Unauthorized() : Ok(ToResponse(user));
    }

    [HttpPut]
    public async Task<IActionResult> Update(UpdateProfileDto dto, CancellationToken cancellationToken)
    {
        var user = await CurrentUser(cancellationToken);
        if (user == null) return Unauthorized();
        var email = emailNormalizer.Normalize(dto.Email);
        if (await context.Users.AnyAsync(x => x.Id != user.Id && x.Email == email, cancellationToken))
            return Conflict(new { message = "Этот адрес уже используется другим пользователем." });
        if (!Models.Contains(dto.AiModel) || !Styles.Contains(dto.AiStyle))
            return BadRequest(new { message = "Выбрана неподдерживаемая модель или стиль Groq." });

        user.FullName = dto.FullName.Trim();
        user.Email = email;
        user.Skills = dto.Skills.Trim();
        var positionTitle = dto.Position.Trim();
        var position = await context.Positions.FirstOrDefaultAsync(x => x.Title == positionTitle, cancellationToken);
        if (position == null)
        {
            position = new TaskManager.Core.Entities.Position { Title = positionTitle };
            context.Positions.Add(position);
        }
        user.Position = position;
        user.AiModel = dto.AiModel;
        user.AiStyle = dto.AiStyle;
        user.DeadlineNotificationsEnabled = dto.DeadlineNotificationsEnabled;
        user.DeadlineReminderHours = dto.DeadlineReminderHours;

        if (user.Organization?.OwnerId == user.Id && dto.OrganizationName != null)
        {
            var name = dto.OrganizationName.Trim();
            if (name.Length < 2) return BadRequest(new { message = "Название организации слишком короткое." });
            var normalized = name.ToUpperInvariant();
            if (await context.Organizations.AnyAsync(x => x.Id != user.OrganizationId && x.NormalizedName == normalized, cancellationToken))
                return Conflict(new { message = "Организация с таким названием уже существует." });
            user.Organization.Name = name;
            user.Organization.NormalizedName = normalized;
        }

        await context.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(user));
    }

    [HttpPost("avatar")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadAvatar(IFormFile file, CancellationToken cancellationToken)
    {
        var user = await CurrentUser(cancellationToken);
        if (user == null) return Unauthorized();
        try
        {
            var path = await imageStorage.SaveAsync(file, "avatars", cancellationToken);
            imageStorage.Delete(user.AvatarPath);
            user.AvatarPath = path;
            await context.SaveChangesAsync(cancellationToken);
            return Ok(ToResponse(user));
        }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpDelete("avatar")]
    public async Task<IActionResult> DeleteAvatar(CancellationToken cancellationToken)
    {
        var user = await CurrentUser(cancellationToken);
        if (user == null) return Unauthorized();
        imageStorage.Delete(user.AvatarPath);
        user.AvatarPath = null;
        await context.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(user));
    }

    private async Task<TaskManager.Core.Entities.User?> CurrentUser(CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return null;
        return await context.Users.Include(x => x.Role).Include(x => x.Position).Include(x => x.Organization).FirstOrDefaultAsync(x => x.Id == id && x.IsActive, cancellationToken);
    }

    private static object ToResponse(TaskManager.Core.Entities.User user) => new
    {
        user.Id, user.FullName, user.Email, user.OrganizationId,
        Role = user.Role.Name, Position = user.Position?.Title, user.Skills, AvatarUrl = user.AvatarPath,
        OrganizationName = user.Organization?.Name,
        IsOrganizationOwner = user.Organization?.OwnerId == user.Id,
        user.AiModel, user.AiStyle, user.DeadlineNotificationsEnabled, user.DeadlineReminderHours
    };
}
