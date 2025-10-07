using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Linq;

namespace PlatformJobsApi.Helpers
{
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>
        /// يرجّع رقم المستخدم من التوكن إن وجد (يدعم nameid / NameIdentifier / sub / user_id وأيضًا الـ URI القديم).
        /// </summary>
        public static int? GetUserId(this ClaimsPrincipal user)
        {
            if (user?.Identity?.IsAuthenticated != true) return null;

            var candidates = new string?[]
            {
                // الأكثر شيوعًا
                user.FindFirstValue(ClaimTypes.NameIdentifier),                  // = nameid
                user.FindFirstValue(JwtRegisteredClaimNames.Sub),                // = sub

                // مفاتيح نصية محتملة
                user.FindFirstValue("nameid"),
                user.FindFirstValue("sub"),
                user.FindFirstValue("user_id"),

                // الـ URI القديم لـ NameIdentifier
                user.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value
            };

            foreach (var raw in candidates)
            {
                if (!string.IsNullOrWhiteSpace(raw) && int.TryParse(raw, out var id))
                    return id;
            }
            return null;
        }

        /// <summary>
        /// يجلب كل الأدوار كما هي مخزّنة في ClaimTypes.Role (مثال: system:Admin أو company:5:Owner).
        /// </summary>
        public static IEnumerable<string> GetRoles(this ClaimsPrincipal user) =>
            user?.FindAll(ClaimTypes.Role).Select(c => c.Value) ?? Enumerable.Empty<string>();
    }
}
