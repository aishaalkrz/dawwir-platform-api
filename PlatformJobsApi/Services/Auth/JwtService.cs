using Microsoft.IdentityModel.Tokens;
using PlatformJobsApi.DTOs.Auth.Login;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using PlatformJobsApi.Services.Auth.Interfaces;

namespace PlatformJobsApi.Services.Auth
{
    public class JwtService : IJwtService
    {
        private readonly IConfiguration _configuration;

        public JwtService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(int userId, string email, List<RoleDto> roles)
        {
            // Claims أساسية
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Email, email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            // أدوار موحّدة داخل ClaimTypes.Role
            foreach (var role in roles)
            {
                var scope = role.RoleScope?.Trim().ToLowerInvariant(); // "system" / "company"
                if (scope == "system")
                {
                    // مثال: system:Admin
                    claims.Add(new Claim(ClaimTypes.Role, $"system:{role.RoleName}"));
                }
                else if (scope == "company" && role.CompanyId.HasValue)
                {
                    // مثال: company:5:Owner أو company:5:Recruiter
                    claims.Add(new Claim(ClaimTypes.Role, $"company:{role.CompanyId}:{role.RoleName}"));
                }
            }

            var keyStr = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("JWT Key is missing in configuration.");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyStr));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var expiresInMinutes = int.TryParse(_configuration["Jwt:ExpiresInMinutes"], out var minutes)
                ? minutes : 60;

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expiresInMinutes),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
