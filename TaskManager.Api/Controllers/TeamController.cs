using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManager.Api.DTOs;
using TaskManager.Core.Entities;
using TaskManager.Infrastructure.Data.Context;
using TaskManager.Api.Services;

namespace TaskManager.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class TeamController(TaskManagerDbContext context) : ControllerBase
{
    [HttpPut("{userId:int}")]
    public async Task<IActionResult> UpdateMember(int userId, [FromBody] UpdateTeamMemberDto dto)
    {
        var manager = await GetOrganizationManager();
        if (manager?.OrganizationId == null) return Forbid();
        if (userId == manager.Id) return BadRequest(new { message = "Свою роль изменить нельзя." });

        var member = await context.Users.Include(x => x.Role).FirstOrDefaultAsync(x => x.Id == userId && x.OrganizationId == manager.OrganizationId && x.IsActive);
        if (member == null) return NotFound(new { message = "Сотрудник не найден." });
        if (!RoleAccess.CanManageMember(manager, member) || !RoleAccess.CanAssignRole(manager, dto.Role))
            return Forbid();
        var role = await context.Roles.FirstOrDefaultAsync(x => x.Name == dto.Role);
        if (role == null) return StatusCode(500, new { message = "Системная роль не найдена." });

        member.RoleId = role.Id;
        await context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{userId:int}")]
    public async Task<IActionResult> RemoveMember(int userId)
    {
        var manager = await GetOrganizationManager();
        if (manager?.OrganizationId == null) return Forbid();
        if (userId == manager.Id) return BadRequest(new { message = "Нельзя удалить себя из команды." });

        var member = await context.Users.Include(x => x.Role).FirstOrDefaultAsync(x => x.Id == userId && x.OrganizationId == manager.OrganizationId && x.IsActive);
        if (member == null) return NotFound(new { message = "Сотрудник не найден." });
        if (!RoleAccess.CanManageMember(manager, member)) return Forbid();
        var applicantRole = await context.Roles.FirstOrDefaultAsync(x => x.Name == "Applicant");
        if (applicantRole == null) return StatusCode(500, new { message = "Роль Applicant не найдена." });

        var assignedTasks = await context.Tasks.Where(x => x.AssigneeId == member.Id).ToListAsync();
        foreach (var task in assignedTasks) task.AssigneeId = null;
        var assignedSubTasks = await context.SubTasks.Where(x => x.AssigneeId == member.Id).ToListAsync();
        foreach (var task in assignedSubTasks) task.AssigneeId = null;
        var memberships = await context.ProjectMembers.Where(x => x.UserId == member.Id).ToListAsync();
        context.ProjectMembers.RemoveRange(memberships);
        var organizationOwnerId = await context.Organizations.Where(x => x.Id == manager.OrganizationId).Select(x => x.OwnerId).FirstAsync();
        var ownedProjects = await context.Projects.Where(x => x.OwnerId == member.Id && x.OrganizationId == manager.OrganizationId).ToListAsync();
        foreach (var project in ownedProjects) project.OwnerId = organizationOwnerId ?? manager.Id;

        // После увольнения прежнее одобрение больше не должно блокировать новую заявку.
        var approvedApplications = await context.OrganizationApplications
            .Where(x => x.UserId == member.Id && x.Status == "Approved")
            .ToListAsync();
        foreach (var application in approvedApplications)
        {
            application.Status = "Rejected";
            application.ReviewedAt = DateTime.UtcNow;
            application.ReviewedById = manager.Id;
        }

        member.OrganizationId = null;
        member.PositionId = null;
        member.RoleId = applicantRole.Id;
        await context.SaveChangesAsync();
        return NoContent();
    }

    private async Task<User?> GetOrganizationManager()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return null;
        var user = await context.Users.Include(x => x.Role).FirstOrDefaultAsync(x => x.Id == userId && x.IsActive);
        if (user?.OrganizationId == null) return null;
        return RoleAccess.CanManageWork(user) ? user : null;
    }
}
