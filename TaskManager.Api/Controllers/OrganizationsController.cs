using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;
using TaskManager.Api.DTOs;
using TaskManager.Core.Entities;
using TaskManager.Infrastructure.Data.Context;

namespace TaskManager.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrganizationsController : ControllerBase
    {
        private readonly TaskManagerDbContext _context;

        public OrganizationsController(TaskManagerDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetOrganizations()
        {
            var organizations = await _context.Organizations
                .AsNoTracking()
                .Select(o => new OrganizationDto
                {
                    Id = o.Id,
                    Name = o.Name,
                    CreateDate = o.CreateDate,
                    OwnerName = o.Owner == null ? null : o.Owner.FullName,
                    OwnerAvatarUrl = o.Owner == null ? null : o.Owner.AvatarPath,
                    EmployeeCount = o.Users.Count(u => u.IsActive),
                    ProjectCount = o.Projects.Count
                })
                .ToListAsync();

            return Ok(organizations);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetOrganizationById(int id)
        {
            var organization = await _context.Organizations
                .AsNoTracking()
                .Where(o => o.Id == id)
                .Select(o => new OrganizationDto
                {
                    Id = o.Id,
                    Name = o.Name,
                    CreateDate = o.CreateDate,
                    OwnerName = o.Owner == null ? null : o.Owner.FullName,
                    OwnerAvatarUrl = o.Owner == null ? null : o.Owner.AvatarPath,
                    EmployeeCount = o.Users.Count(u => u.IsActive),
                    ProjectCount = o.Projects.Count
                })
                .FirstOrDefaultAsync();

            if (organization == null)
                return NotFound();
            return Ok(organization);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> CreateOrganization(
            [FromBody] CreateOrganizationDto dto)
        {
            var userIdText = User.FindFirstValue(
                ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdText, out int userId))
                return Unauthorized();

            var name = dto.Name?.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest("Название не может быть пустым.");

            var normalizedName = name.ToUpperInvariant();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null || !user.IsActive)
                return Unauthorized();
            if (user.Role.Name != "Applicant" ||
                user.OrganizationId != null)
            {
                return Conflict(
                    "Создавать организацию может только соискатель, " +
                    "который ещё не состоит в организации.");
            }

            var nameExists = await _context.Organizations
                .AnyAsync(o => o.NormalizedName == normalizedName);
            if (nameExists)
                return Conflict(
                    "Организация с таким названием уже существует.");

            var adminRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.Name == "Admin");
            if (adminRole == null)
                return StatusCode(500, "Роль Admin не найдена.");
            var organization = new Organization
            {
                Name = name,
                NormalizedName = normalizedName,
                OwnerId = user.Id
            };

            _context.Organizations.Add(organization);
            try
            {
                await _context.SaveChangesAsync();

                user.OrganizationId = organization.Id;
                user.RoleId = adminRole.Id;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx &&
                      (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                await transaction.RollbackAsync();

                return Conflict(
                    "Название организации занято или возник конфликт данных.");
            }
            return CreatedAtAction(
                nameof(GetOrganizationById),
                new { id = organization.Id },
                new OrganizationDto
                {
                    Id = organization.Id,
                    Name = organization.Name,
                    CreateDate = organization.CreateDate,
                    OwnerName = user.FullName,
                    OwnerAvatarUrl = user.AvatarPath,
                    EmployeeCount = 1,
                    ProjectCount = 0
                });
        }

        [Authorize]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateOrganizationById(
            int id,
            [FromBody] UpdateOrganizationDto dto)
        {
            var userIdText = User.FindFirstValue(
                ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdText, out int userId))
                return Unauthorized();

            var user = await _context.Users.FindAsync(userId);
            if (user == null || !user.IsActive)
                return Unauthorized();

            var organization =
                await _context.Organizations.FindAsync(id);
            if (organization == null)
                return NotFound();
            if (organization.OwnerId != user.Id ||
                user.OrganizationId != id)
            {
                return Forbid();
            }

            var name = dto.Name?.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest("Название не может быть пустым.");

            var normalizedName = name.ToUpperInvariant();

            var nameExists = await _context.Organizations
                .AnyAsync(o => o.NormalizedName == normalizedName &&
                               o.Id != id);
            if (nameExists)
                return Conflict("Название уже занято.");

            organization.Name = name;
            organization.NormalizedName = normalizedName;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx &&
                      (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                return Conflict("Название уже занято.");
            }
            return NoContent();
        }

        [Authorize]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteOrganizationById(int id)
        {
            var userIdText = User.FindFirstValue(
                ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdText, out int userId))
                return Unauthorized();

            var user = await _context.Users.FindAsync(userId);
            if (user == null || !user.IsActive)
                return Unauthorized();

            var organization =
                await _context.Organizations.FindAsync(id);

            if (organization == null)
                return NotFound();
            if (organization.OwnerId != user.Id ||
                user.OrganizationId != id)
            {
                return Forbid();
            }

            return Conflict(
                "Удаление организации пока отключено.");
        }
    }
}
