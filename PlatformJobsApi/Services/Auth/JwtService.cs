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

        // الأدوار التي تُعتبر "مدير شركة"
        private static readonly HashSet<string> ManagerRoleNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Owner", "Recruiter", "HR"
        };

        public JwtService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(int userId, string email, List<RoleDto> roles, Guid securityStamp)
        {
            if (securityStamp == Guid.Empty) throw new InvalidOperationException("Account security state is missing.");
            // Claims أساسية
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),       // sub للمكتبات/SignalR
                new Claim(ClaimTypes.Email, email),
                new Claim(AccountTokenValidator.StampClaim, securityStamp.ToString("D")),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            // سنبقي ClaimTypes.Role كما هو (system:X / company:{id}:{RoleName})
            // ونجمّع قائمتين إضافيتين: managers / members
            var memberCompanyIds = new HashSet<int>();
            var managerCompanyIds = new HashSet<int>();

            foreach (var role in roles ?? new List<RoleDto>())
            {
                var scope = role.RoleScope?.Trim();
                var name = role.RoleName?.Trim();

                if (string.Equals(scope, "System", StringComparison.OrdinalIgnoreCase))
                {
                    // مثال: system:Admin
                    if (!string.IsNullOrWhiteSpace(name))
                        claims.Add(new Claim(ClaimTypes.Role, $"system:{name}"));
                }
                else if (string.Equals(scope, "Company", StringComparison.OrdinalIgnoreCase) && role.CompanyId.HasValue)
                {
                    var cid = role.CompanyId.Value;
                    memberCompanyIds.Add(cid);

                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        // مثال: company:5:Owner
                        claims.Add(new Claim(ClaimTypes.Role, $"company:{cid}:{name}"));

                        if (ManagerRoleNames.Contains(name))
                            managerCompanyIds.Add(cid);
                    }
                }
            }

            // Claims مشتقّة للاستهلاك السهل في الواجهة
            if (memberCompanyIds.Count > 0)
                claims.Add(new Claim("company_member_ids", string.Join(",", memberCompanyIds)));

            if (managerCompanyIds.Count > 0)
                claims.Add(new Claim("company_manager_ids", string.Join(",", managerCompanyIds)));

            // توليد التوكن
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
