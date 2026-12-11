using Microsoft.AspNetCore.Mvc;
using TaskManager.Infrastructure.Data.Context;
using TaskManager.Api.Services;
using TaskManager.Api.DTOs;
using Microsoft.EntityFrameworkCore;
using TaskManager.Core.Entities;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace TaskManager.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly TaskManagerDbContext _context;
        private readonly PasswordService _passwordService;
        private readonly JwtService _jwtService;
        private readonly PasswordResetService _passwordResetService;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<AuthController> _logger;
        private readonly EmailNormalizer _emailNormalizer;
        private readonly IConfiguration _configuration;
        private readonly DeadlineClock _deadlineClock;

        public AuthController(
            TaskManagerDbContext context,
            PasswordService passwordService,
            JwtService jwtService,
            PasswordResetService passwordResetService,
            IEmailSender emailSender,
            EmailNormalizer emailNormalizer,
            IConfiguration configuration,
            DeadlineClock deadlineClock,
            ILogger<AuthController> logger)
        {
            _context = context;
            _passwordService = passwordService;
            _jwtService = jwtService;
            _passwordResetService = passwordResetService;
            _emailSender = emailSender;
            _emailNormalizer = emailNormalizer;
            _configuration = configuration;
            _deadlineClock = deadlineClock;
            _logger = logger;
        }
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            var email = _emailNormalizer.Normalize(dto.Email);
            var gmailUsers = email.EndsWith("@gmail.com")
                ? await _context.Users.Where(u => u.Email.EndsWith("@gmail.com") || u.Email.EndsWith("@googlemail.com")).ToListAsync()
                : [];
            var emailExist = await _context.Users.AnyAsync(u => u.Email == email)
                || gmailUsers.Any(u => _emailNormalizer.Normalize(u.Email) == email);
            if (emailExist)
            {
                return Conflict("Пользователь с таким email уже существует");
            }
            var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Applicant");
            if (role == null)
            {
                return StatusCode(500, "Роль Applicant не найдена.");
            }

            var positionTitle = dto.Position.Trim();
            var position = await _context.Positions.FirstOrDefaultAsync(x => x.Title == positionTitle);
            if (position == null)
            {
                position = new Position { Title = positionTitle };
                _context.Positions.Add(position);
            }

            var user = new User
            {
                FullName = dto.FullName,
                Email = email,
                RoleId = role.Id,
                OrganizationId = null,
                Position = position,
                Skills = dto.Skills.Trim()
            };
            user.PasswordHash = _passwordService.HashPassword(user, dto.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return StatusCode(201, new
            {

                user.Id,
                user.FullName,
                user.Email,
                Role = role.Name,
                Position = position.Title,
                user.Skills
            });
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var email = _emailNormalizer.Normalize(dto.Email);

            var user = await _context.Users.Include(u => u.Role).Include(u => u.Position).Include(u => u.Organization).FirstOrDefaultAsync(u => u.Email == email);
            if (user == null && email.EndsWith("@gmail.com"))
            {
                var candidates = await _context.Users.Include(u => u.Role).Include(u => u.Position).Include(u => u.Organization)
                    .Where(u => u.Email.EndsWith("@gmail.com") || u.Email.EndsWith("@googlemail.com"))
                    .ToListAsync();
                user = candidates.FirstOrDefault(u => _emailNormalizer.Normalize(u.Email) == email);
            }

            if (user == null || !user.IsActive)
            {
                return Unauthorized("Не верный пароль или email.");
            }
            var isValidPassword = _passwordService.VerifyPassword(user, dto.Password);
            if (!isValidPassword)
            {
                return Unauthorized("Не верный пароль или email.");
            }
            var token = _jwtService.GenerateToken(user);

            return Ok(new
            {
                Token = token,
                User = new { user.Id, user.FullName, user.Email, user.OrganizationId, Role = user.Role.Name, Position = user.Position == null ? null : user.Position.Title, user.Skills, AvatarUrl = user.AvatarPath, OrganizationName = user.Organization?.Name, IsOrganizationOwner = user.Organization?.OwnerId == user.Id, user.DeadlineNotificationsEnabled, user.DeadlineReminderHours }
            });
        }

        [EnableRateLimiting("auth")]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
        {
            if (!_configuration.GetValue("PasswordReset:Enabled", false))
            {
                return StatusCode(503, new { message = "Восстановление пароля временно недоступно." });
            }
            var useDailyCode = string.Equals(_configuration["PasswordReset:Mode"], "DailyCode", StringComparison.OrdinalIgnoreCase);
            if (!useDailyCode && !_emailSender.IsConfigured)
            {
                _logger.LogWarning("Запрос восстановления отклонён: почтовый сервис приложения не настроен");
                return StatusCode(503, new { message = "Сейчас не удалось отправить письмо. Попробуйте позже или обратитесь к администратору приложения." });
            }
            var email = _emailNormalizer.Normalize(dto.Email);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
            if (user == null && email.EndsWith("@gmail.com"))
            {
                var candidates = await _context.Users.Where(u => u.IsActive && (u.Email.EndsWith("@gmail.com") || u.Email.EndsWith("@googlemail.com"))).ToListAsync();
                user = candidates.FirstOrDefault(u => _emailNormalizer.Normalize(u.Email) == email);
            }

            // Один и тот же ответ не позволяет определить, зарегистрирован ли адрес.
            if (user == null)
                return Ok(new { message = "Если адрес зарегистрирован, код отправлен на почту." });

            var now = DateTime.UtcNow;
            var activeCodes = await _context.PasswordResetCodes
                .Where(x => x.UserId == user.Id && x.UsedAt == null && x.ExpiresAt > now)
                .ToListAsync();
            foreach (var activeCode in activeCodes)
                activeCode.UsedAt = now;

            var code = useDailyCode
                ? _deadlineClock.Today.ToString("ddMMyy", System.Globalization.CultureInfo.InvariantCulture)
                : _passwordResetService.CreateCode();
            _context.PasswordResetCodes.Add(new PasswordResetCode
            {
                UserId = user.Id,
                CodeHash = _passwordResetService.HashCode(_emailNormalizer.Normalize(user.Email), code),
                CreatedAt = now,
                ExpiresAt = useDailyCode
                    ? _deadlineClock.DueAtUtc(_deadlineClock.Today.ToDateTime(TimeOnly.MinValue))
                    : now.AddMinutes(10)
            });
            await _context.SaveChangesAsync();

            if (!useDailyCode)
            {
                try
                {
                    await _emailSender.SendPasswordResetCodeAsync(user.Email, user.FullName, code);
                }
                catch (InvalidOperationException ex)
                {
                    _logger.LogWarning(ex, "Почтовый сервис не настроен для восстановления пароля");
                    return StatusCode(503, new { message = "Сейчас не удалось отправить письмо. Попробуйте позже или обратитесь к администратору приложения." });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Не удалось отправить код восстановления пользователю {UserId}", user.Id);
                    return StatusCode(503, new { message = "Сейчас не удалось отправить письмо. Попробуйте позже или обратитесь к администратору приложения." });
                }
            }

            return Ok(new { message = "Если адрес зарегистрирован, код отправлен на почту." });
        }

        [EnableRateLimiting("auth")]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
        {
            if (!_configuration.GetValue("PasswordReset:Enabled", false))
                return StatusCode(503, new { message = "Восстановление пароля временно недоступно." });

            var email = _emailNormalizer.Normalize(dto.Email);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
            if (user == null && email.EndsWith("@gmail.com"))
            {
                var candidates = await _context.Users.Where(u => u.IsActive && (u.Email.EndsWith("@gmail.com") || u.Email.EndsWith("@googlemail.com"))).ToListAsync();
                user = candidates.FirstOrDefault(u => _emailNormalizer.Normalize(u.Email) == email);
            }
            if (user == null)
                return BadRequest(new { message = "Неверный или просроченный код." });

            var now = DateTime.UtcNow;
            var reset = await _context.PasswordResetCodes
                .Where(x => x.UserId == user.Id && x.UsedAt == null && x.ExpiresAt > now && x.FailedAttempts < 5)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();

            if (reset == null)
                return BadRequest(new { message = "Неверный или просроченный код." });

            if (!_passwordResetService.Verify(reset.CodeHash, email, dto.Code))
            {
                reset.FailedAttempts++;
                await _context.SaveChangesAsync();
                return BadRequest(new { message = "Неверный или просроченный код." });
            }

            user.PasswordHash = _passwordService.HashPassword(user, dto.NewPassword);
            reset.UsedAt = now;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Пароль изменён. Теперь можно войти с новым паролем." });
        }
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetMe()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Unauthorized();
            var user = await _context.Users.Include(x => x.Role).Include(x => x.Position).Include(x => x.Organization).FirstOrDefaultAsync(x => x.Id == userId);
            return user == null
                ? Unauthorized()
                : Ok(new { user.Id, user.FullName, user.Email, user.OrganizationId, Role = user.Role.Name, Position = user.Position == null ? null : user.Position.Title, user.Skills, AvatarUrl = user.AvatarPath, OrganizationName = user.Organization?.Name, IsOrganizationOwner = user.Organization?.OwnerId == user.Id, user.DeadlineNotificationsEnabled, user.DeadlineReminderHours });
        }
    }
}
