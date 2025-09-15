using Microsoft.AspNetCore.Authorization;
namespace PlatformJobsApi.Middlewares.Authorization
{
    public class CompanyRoleRequirement : IAuthorizationRequirement
    {
        public string[] Roles { get; }
        public CompanyRoleRequirement(params string[] roles) => Roles = roles;
    }
}
