using Microsoft.AspNetCore.Authorization;
namespace PlatformJobsApi.Middlewares.Authorization
{
    public class CompanyRoleHandler : AuthorizationHandler<CompanyRoleRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext ctx, CompanyRoleRequirement req)
        {
            if (ctx.Resource is HttpContext http &&
                http.Request.RouteValues.TryGetValue("companyId", out var cidObj) &&
                int.TryParse(cidObj?.ToString(), out var routeCid))
            {
                var ok = ctx.User.FindAll("company_role").Any(cl =>
                {
                    var parts = cl.Value.Split(':', 2);
                    if (parts.Length != 2 || !int.TryParse(parts[1], out var claimCid)) return false;
                    var roleName = parts[0];
                    return claimCid == routeCid &&
                           req.Roles.Any(r => r.Equals(roleName, StringComparison.OrdinalIgnoreCase));
                });

                if (ok) ctx.Succeed(req);
            }
            return Task.CompletedTask;
        }
    }
}
