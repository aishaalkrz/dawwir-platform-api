using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace PlatformJobsApi.Helpers
{
    public static class ClaimsExtensions
    {
        /// <summary>
        /// يرجّع رقم المستخدم من التوكن إن وجد (NameIdentifier أو nameid أو sub).
        /// </summary>
        public static int? GetUserId(this ClaimsPrincipal user)
        {
            if (user == null) return null;

            // جرّب عدّة مفاتيح شائعة
            var idStr =
                user.FindFirstValue(ClaimTypes.NameIdentifier) ?? // default اللي نولّدها في JwtService
                user.FindFirst("nameid")?.Value ??                 // بعض الأنظمة تضعها نصياً
                user.FindFirstValue(JwtRegisteredClaimNames.Sub) ??// sub
                user.FindFirst("sub")?.Value;

            return int.TryParse(idStr, out var id) ? id : (int?)null;
        }
    }
}
