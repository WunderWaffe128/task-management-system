using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Infrastructure.Data.Context;
using TaskManager.Api.DTOs;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskManager.Core.Entities;
using TaskManager.Api.Services;

namespace TaskManager.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class OrganizationApplicationsController : ControllerBase
    {
        private readonly TaskManagerDbContext _context;
        public OrganizationApplicationsController(TaskManagerDbContext context)
        {
            _context = context;
        }
        [HttpPost]
        public async Task<IActionResult> CreateApplication([FromBody] CreateOrganizationApplicationDto dto)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized("Не удалось определить пользователя.");
            }
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsActive);
            if (user == null)
            {
                return Unauthorized("Пользователь не найден или неактивен.");
            }
            if (user.OrganizationId != null)
            {
                return Conflict("Вы уже состоите в организации.");
            }
            var organization = await _context.Organizations.FirstOrDefaultAsync(o => o.Id == dto.OrganizationId);
            if (organization == null)
            {
                return NotFound("Организация не найдена.");
            }
            if(organization.OwnerId == userId)
            {
                return BadRequest("Вы являетесь владельцем этой организации.");
            }
            var applicationExist = await _context.OrganizationApplications.FirstOrDefaultAsync(a => a.UserId == userId &&
                                                                           a.OrganizationId == dto.OrganizationId &&
                                                                           a.Status == "Pending");
            if (applicationExist != null)
            {
                return Conflict("Вы уже отправили заявку в эту организацию.");
            }
            var application = new OrganizationApplication
            {
                UserId = userId,
                OrganizationId = dto.OrganizationId,
                Message = dto.Message,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            _context.OrganizationApplications.Add(application);
            await _context.SaveChangesAsync();
            return StatusCode(201, new
            {
                message = "Заявка успешно отправлена",
                applicationId = application.Id,
                status = application.Status,
                createdAt = application.CreatedAt
            });
        }
        [HttpGet("{organizationId:int}")]
        public async Task<IActionResult> GetApllications(int organizationId)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized("Не удалось определить пользователя");
            }
            var organization = await _context.Organizations.FirstOrDefaultAsync(o => o.Id == organizationId);
            if(organization == null)
            {
                return NotFound("Организация не найдена.");
            }
            var reviewer = await _context.Users.Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Id == userId && x.OrganizationId == organizationId && x.IsActive);
            if (!RoleAccess.CanReviewApplications(reviewer)) return Forbid();
            var applications = await _context.OrganizationApplications.Where(a => a.OrganizationId == organizationId &&
                                                                             a.Status == "Pending")
                                                                      .OrderByDescending(a => a.CreatedAt)
                                                                      .Select(a => new OrganizationApplicationDto
                                                                      {
                                                                          Id = a.Id,
                                                                          UserId = a.UserId,
                                                                          FullName = a.User.FullName,
                                                                          Email = a.User.Email,
                                                                          AvatarUrl = a.User.AvatarPath,
                                                                          OrganizationId = a.OrganizationId,
                                                                          Message = a.Message,
                                                                          Status = a.Status,
                                                                          CreatedAt = a.CreatedAt

                                                                      })
                                                                      .ToListAsync();
            return Ok(applications);
        }
        [HttpGet("my")]
        public async Task<IActionResult> GetMyApplications()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized("Не удалось определить пользователя.");
            }
            var userExist = await _context.Users.AnyAsync(u => u.Id == userId && u.IsActive);
            if (!userExist)
            {
                return Unauthorized("Пользователь не найден или неактивен.");
            }
            var applications = await _context.OrganizationApplications
                                             .Where(a => a.UserId == userId)
                                             .OrderByDescending(a => a.CreatedAt)
                                             .Select(a => new OrganizationApplicationDto
                                             {
                                                 Id = a.Id,
                                                 UserId = a.UserId,
                                                 FullName = a.User.FullName,
                                                 Email = a.User.Email,
                                                 AvatarUrl = a.User.AvatarPath,
                                                 OrganizationId = a.OrganizationId,
                                                 Message = a.Message,
                                                 Status = a.Status,
                                                 CreatedAt = a.CreatedAt
                                             })
                                             .ToListAsync();

            return Ok(applications);
        }
        [HttpPost("{applicationId:int}/approve")]
        public async Task<IActionResult> ApproveApplication(int applicationId, [FromBody] ReviewApplicationDto dto)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized("Не удалось определить пользователя.");
            }
            var application = await _context.OrganizationApplications.FirstOrDefaultAsync(a => a.Id == applicationId);
            if (application == null)
            {
                return NotFound("Заявка не найдена.");
            }
            var organization = await _context.Organizations.FirstOrDefaultAsync(o => o.Id == application.OrganizationId);
            if(organization == null)
            {
                return NotFound("Организация не найдена.");
            }
            var reviewer = await _context.Users.Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Id == userId && x.OrganizationId == organization.Id && x.IsActive);
            if (!RoleAccess.CanReviewApplications(reviewer)) return Forbid();
            if (!RoleAccess.CanAssignRole(reviewer!, dto.Role))
                return BadRequest(new { message = "Вы не можете назначить выбранную роль." });
            if(application.Status != "Pending")
            {
                return Conflict("Заявка уже рассмотрена");
            }
            var applicant = await _context.Users.FirstOrDefaultAsync(u => u.Id == application.UserId && u.IsActive);
            if(applicant == null)
            {
                return NotFound("Пользователь, оставивший заявку, не найден или неактивен.");
            }
            if(applicant.Id == userId)
            {
                return Conflict("Нельзя принять собсвенную заявку");
            }
            if(applicant.OrganizationId != null)
            {
                return Conflict("Пользователь уже состоит в организации.");
            }
            var employeeRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == dto.Role);
            if (employeeRole == null)
            {
                return StatusCode(500, "Выбранная роль не найдена.");
            }
            applicant.OrganizationId = organization.Id;
            applicant.RoleId = employeeRole.Id;

            var staleApprovals = await _context.OrganizationApplications
                .Where(a => a.UserId == applicant.Id && a.Id != application.Id && a.Status == "Approved")
                .ToListAsync();
            foreach (var staleApproval in staleApprovals)
            {
                staleApproval.Status = "Rejected";
                staleApproval.ReviewedAt = DateTime.UtcNow;
                staleApproval.ReviewedById = userId;
            }
            application.Status = "Approved";
            application.ReviewedAt = DateTime.UtcNow;
            application.ReviewedById = userId;

            await _context.SaveChangesAsync();
            return Ok(new
            {
                message = "Заявка успешно принята. Пользователь добавлен в организацию",
                applicationId = application.Id,
                userId = applicant.Id,
                organizationId = organization.Id,
                status = application.Status,
                reviewedAt =application.ReviewedAt
            });
        }
        
        [HttpPost("{applicationId:int}/reject")]
        public async Task<IActionResult> RejectApplication(int applicationId)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized("Не удалось определить пользователя.");
            }
            var application = await _context.OrganizationApplications.FirstOrDefaultAsync(a => a.Id == applicationId);
            if(application == null)
            {
                return NotFound("Заявка не найдена.");
            }
            var organization = await _context.Organizations.FirstOrDefaultAsync(o => o.Id == application.OrganizationId);
            if(organization == null)
            {
                return NotFound("Организация не найдена.");
            }
            var reviewer = await _context.Users.Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Id == userId && x.OrganizationId == organization.Id && x.IsActive);
            if (!RoleAccess.CanReviewApplications(reviewer)) return Forbid();
            if (application.Status != "Pending")
            {
                return Conflict("Заявка уже рассмотрена.");
            }
            application.Status = "Rejected";
            application.ReviewedAt = DateTime.UtcNow;
            application.ReviewedById = userId;

            await _context.SaveChangesAsync();
            return Ok(new
            {
                message = "Заявка отклонена",
                applicationId = application.Id,
                userId = application.UserId,
                organizationId = application.OrganizationId,
                status = application.Status,
                reviewedAt = application.ReviewedAt
            });
        }
    }
}
