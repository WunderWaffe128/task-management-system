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
public sealed class ProjectsController(TaskManagerDbContext context, DeadlineClock deadlineClock) : ControllerBase
{
    private static readonly string[] Statuses = ["Planning", "Active", "On Hold", "Completed", "Cancelled"];

    [HttpGet]
    public async Task<IActionResult> GetProjects()
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Ok(Array.Empty<ProjectListDto>());

        var projects = await context.Projects
            .Where(x => x.OrganizationId == user.OrganizationId)
            .OrderBy(x => x.Deadline)
            .Select(x => new ProjectListDto(
                x.Id, x.Title, x.Description, x.Status, x.StartDate, x.Deadline, x.Color, x.Tasks.Count))
            .ToListAsync();
        return Ok(projects);
    }

    [HttpPost]
    public async Task<IActionResult> CreateProject([FromBody] SaveProjectDto dto)
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null)
            return BadRequest(new { message = "Сначала создайте организацию или вступите в неё." });
        if (!RoleAccess.CanManageWork(user)) return Forbid();
        if (!Statuses.Contains(dto.Status))
            return BadRequest(new { message = "Неизвестный статус проекта." });
        if (dto.StartDate.HasValue && dto.Deadline.HasValue && dto.Deadline.Value.Date < dto.StartDate.Value.Date)
            return BadRequest(new { message = "Срок проекта не может быть раньше даты начала." });

        var project = new Project
        {
            OrganizationId = user.OrganizationId.Value,
            OwnerId = user.Id,
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Status = dto.Status,
            StartDate = dto.StartDate.HasValue ? deadlineClock.NormalizeDate(dto.StartDate.Value) : null,
            Deadline = dto.Deadline.HasValue ? deadlineClock.NormalizeDate(dto.Deadline.Value) : null,
            Color = dto.Color,
            CreatedDate = DateTime.UtcNow
        };
        context.Projects.Add(project);
        await context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetProjects), new { id = project.Id }, project.Id);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateProject(int id, [FromBody] SaveProjectDto dto)
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        if (!RoleAccess.CanManageWork(user)) return Forbid();
        var project = await context.Projects.FirstOrDefaultAsync(x => x.Id == id && x.OrganizationId == user.OrganizationId);
        if (project == null) return NotFound();
        if (!Statuses.Contains(dto.Status)) return BadRequest(new { message = "Неизвестный статус проекта." });
        if (dto.StartDate.HasValue && dto.Deadline.HasValue && dto.Deadline.Value.Date < dto.StartDate.Value.Date)
            return BadRequest(new { message = "Срок проекта не может быть раньше даты начала." });

        project.Title = dto.Title.Trim();
        project.Description = dto.Description.Trim();
        project.Status = dto.Status;
        project.StartDate = dto.StartDate.HasValue ? deadlineClock.NormalizeDate(dto.StartDate.Value) : null;
        project.Deadline = dto.Deadline.HasValue ? deadlineClock.NormalizeDate(dto.Deadline.Value) : null;
        project.Color = dto.Color;
        await context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProject(int id)
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Unauthorized();
        if (!RoleAccess.CanManageWork(user)) return Forbid();
        var project = await context.Projects.FirstOrDefaultAsync(x => x.Id == id && x.OrganizationId == user.OrganizationId);
        if (project == null) return NotFound();
        var memberships = await context.ProjectMembers.Where(x => x.ProjectId == project.Id).ToListAsync();
        context.ProjectMembers.RemoveRange(memberships);
        context.Projects.Remove(project);
        await context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("members")]
    public async Task<IActionResult> GetOrganizationMembers()
    {
        var user = await CurrentUserAsync();
        if (user?.OrganizationId == null) return Ok(Array.Empty<object>());
        var members = await context.Users
            .Where(x => x.OrganizationId == user.OrganizationId && x.IsActive)
            .OrderBy(x => x.FullName)
            .Select(x => new
            {
                x.Id,
                x.FullName,
                x.Email,
                AvatarUrl = x.AvatarPath,
                x.Skills,
                Role = x.Role.Name,
                Position = x.Position == null ? null : x.Position.Title,
                IsOwner = x.Organization != null && x.Organization.OwnerId == x.Id
            })
            .ToListAsync();
        return Ok(members);
    }

    private async Task<User?> CurrentUserAsync()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return null;
        return await context.Users.Include(x => x.Role).FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
    }
}
