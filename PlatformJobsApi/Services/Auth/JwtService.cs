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
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email)
            };

            // إضافة الأدوار كـ claims
            foreach (var role in roles)
            {
                if (role.RoleScope == "System")
                {
                    claims.Add(new Claim("system_role", role.RoleName));
                }
                else if (role.RoleScope == "Company" && role.CompanyId.HasValue)
                {
                    claims.Add(new Claim("company_role", $"{role.RoleName}:{role.CompanyId}"));
                }
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(int.Parse(_configuration["Jwt:ExpiresInMinutes"]!)),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}