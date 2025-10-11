using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace PlatformJobsApi.Auth;

public sealed class CompanyRoleHandler : AuthorizationHandler<CompanyRoleRequirement>
{
    private readonly IHttpContextAccessor _http;

    public CompanyRoleHandler(IHttpContextAccessor http)
    {
        _http = http;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CompanyRoleRequirement requirement)
    {
        var httpContext = _http.HttpContext;
        if (httpContext is null)
            return Task.CompletedTask;

        // جرّب الحصول على companyId من الراوت
        int companyId = 0;
        if (httpContext.GetRouteData()?.Values.TryGetValue(requirement.RouteKey, out var raw) == true)
        {
            _ = int.TryParse(raw?.ToString(), out companyId);
        }
        // fallback: أحيانًا يأتي كـ query
        if (companyId == 0 && httpContext.Request.Query.TryGetValue(requirement.RouteKey, out var qv))
        {
            _ = int.TryParse(qv.ToString(), out companyId);
        }
        if (companyId == 0)
            return Task.CompletedTask; // لا نمنح السماح إن لم نعرف الشركة

        // نبني أسماء الـ Claims المطلوبة: company:{id}:{Role}
        var claims = context.User.FindAll(ClaimTypes.Role);
        var ok = claims.Any(c =>
        {
            var v = c.Value ?? string.Empty;          // مثال: "company:5:Owner"
            if (!v.StartsWith($"company:{companyId}:", StringComparison.OrdinalIgnoreCase))
                return false;

            // آخر جزء هو اسم الدور
            var parts = v.Split(':', StringSplitOptions.RemoveEmptyEntries);
            var roleName = parts.Length >= 3 ? parts[2] : string.Empty;

            return requirement.AllowedRoles.Any(ar =>
                string.Equals(ar, roleName, StringComparison.OrdinalIgnoreCase));
        });

        if (ok) context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
