using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using TaskManager.Core.Entities;

namespace TaskManager.Api.Services
{
    public class JwtService
    {
        private readonly IConfiguration _configuration;

        public JwtService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };
            var jwtSection = _configuration.GetSection("Jwt");
            var issuer = jwtSection["Issuer"] //код выдал токен
                ?? throw new InvalidOperationException("Jwt Issuer не настроен.");
            var audience = jwtSection["Audience"] //Для какого приложения
                ?? throw new InvalidOperationException("Jwt Audience не настроен.");
            var signingKey = jwtSection["SigningKey"]// подпись токена
                ?? throw new InvalidOperationException("JWT Signing не настроен.");
            var expiresMinutes = jwtSection.GetValue<int>("ExpiresMinutes");

            if(expiresMinutes <= 0)
            {
                throw new InvalidOperationException("Срок действия JWT  должен быть больше 0.");
            }

            var key = new SymmetricSecurityKey(
                Convert.FromBase64String(signingKey));

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
                signingCredentials: credentials);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
