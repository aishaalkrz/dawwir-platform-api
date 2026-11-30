using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;

internal static class ApplicationCompanySecurityChecks
{
    public static async Task RunAsync(HttpClient client, PlatformJobsContext db, Action<User?> login,
        User applicant, User unrelated, User owner, User foreignOwner, Company company, Company foreignCompany, Job job)
    {
        void Check(bool ok, string label)
        { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine("PASS DW53: " + label); }
        async Task Status(HttpResponseMessage response, HttpStatusCode expected, string label)
        { using (response) { Check(response.StatusCode == expected, label + " [" + (int)response.StatusCode + "]"); await response.Content.ReadAsByteArrayAsync(); } }
        var application = await db.Orders.AsNoTracking().SingleAsync(o => o.UserId == applicant.UserId && o.JobId == job.JobId);
        await db.Orders.Where(o => o.OrderId == application.OrderId).ExecuteUpdateAsync(s => s.SetProperty(o => o.Note, "Synthetic company-only note"));
        var route = $"/api/orders/{application.OrderId}";

        login(null); await Status(await client.GetAsync(route), HttpStatusCode.Unauthorized, "anonymous application detail denied");
        login(applicant);
        using (var response = await client.GetAsync(route))
        {
            Check(response.IsSuccessStatusCode, "applicant reads own application");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Check(json.RootElement.GetProperty("note").ValueKind == JsonValueKind.Null, "applicant never receives private company note");
            Check(json.RootElement.GetProperty("resumePath").GetString() == application.ResumePath, "resume reference contract preserved");
        }
        login(unrelated); await Status(await client.GetAsync(route), HttpStatusCode.NotFound, "unrelated applicant denied");
        login(foreignOwner); await Status(await client.GetAsync(route), HttpStatusCode.NotFound, "other company's Owner denied");
        login(owner);
        using (var response = await client.GetAsync(route))
        {
            Check(response.IsSuccessStatusCode, "current Owner reads actual company application");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Check(json.RootElement.GetProperty("note").GetString() == "Synthetic company-only note", "company note remains available to authorized manager");
        }
        await Status(await client.GetAsync($"/api/resumes/application/{application.OrderId}"), HttpStatusCode.OK, "DW52 authorized company resume download retained");

        await Status(await client.GetAsync($"/api/orders/company/{company.CompanyId}/stats"), HttpStatusCode.OK, "current company role authorizes existing policy-only route");
        // Revoke only this synthetic fixture membership; retain its already-issued JWT.
        await db.CompanyUsers.Where(c => c.UserId == owner.UserId && c.CompanyId == company.CompanyId).ExecuteDeleteAsync();
        await Status(await client.GetAsync(route), HttpStatusCode.NotFound, "revoked membership denied despite stale Owner claim");
        await Status(await client.GetAsync($"/api/orders/company/{company.CompanyId}/stats"), HttpStatusCode.Forbidden, "revoked company claim cannot authorize policy-only route");
        await Status(await client.GetAsync($"/api/resumes/application/{application.OrderId}"), HttpStatusCode.NotFound, "DW52 revoked company resume access denied");
        await Status(await client.PutAsJsonAsync($"/api/orders/company/{company.CompanyId}/orders/{application.OrderId}/hire", new { hiredForJobId = job.JobId }),
            HttpStatusCode.Forbidden, "revoked manager cannot hire with stale claim");
        var ownerRole = await db.Roles.SingleAsync(r => r.RoleName == "Owner" && r.RoleScope == "Company");
        var hrRole = await db.Roles.SingleAsync(r => r.RoleName == "HR" && r.RoleScope == "Company");
        var systemRole = await db.Roles.FirstAsync(r => r.RoleScope == "System");
        db.CompanyUsers.Add(new CompanyUser { UserId = owner.UserId, CompanyId = company.CompanyId, RoleId = ownerRole.RoleId, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var suffix = Guid.NewGuid().ToString("N");
        var hr = new User { FullName = "DW53 synthetic HR", Email = suffix + "@example.invalid", NationalNumber = "999" + RandomNumberGenerator.GetInt32(10000000, 100000000),
            IsActive = true, NationalStatus = "Not Required", CreatedAt = DateTime.UtcNow,
            PasswordHash = new PasswordHasher<User>().HashPassword(null!, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))) };
        db.Users.Add(hr); await db.SaveChangesAsync();
        db.CompanyUsers.Add(new CompanyUser { UserId = hr.UserId, CompanyId = company.CompanyId, RoleId = hrRole.RoleId, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        var ownerMembership = await db.CompanyUsers.AsNoTracking().SingleAsync(c => c.UserId == owner.UserId && c.CompanyId == company.CompanyId);
        var hrMembership = await db.CompanyUsers.AsNoTracking().SingleAsync(c => c.UserId == hr.UserId && c.CompanyId == company.CompanyId);
        var team = $"/api/companie/{company.CompanyId}/team";
        login(hr);
        await Status(await client.PostAsJsonAsync(team, new { userId = unrelated.UserId, roleId = ownerRole.RoleId }), HttpStatusCode.Forbidden, "HR cannot create an Owner membership");
        await Status(await client.PutAsJsonAsync(team + $"/{hrMembership.CompanyUserId}", new { roleId = ownerRole.RoleId }), HttpStatusCode.Forbidden, "HR cannot promote self to Owner");
        await Status(await client.PutAsJsonAsync(team + $"/{ownerMembership.CompanyUserId}", new { roleId = ownerRole.RoleId }), HttpStatusCode.Forbidden, "HR cannot submit Owner assignment even as a no-op");
        await Status(await client.PutAsJsonAsync(team + $"/{ownerMembership.CompanyUserId}", new { roleId = hrRole.RoleId }), HttpStatusCode.BadRequest, "HR cannot demote the last Owner");
        await Status(await client.PostAsJsonAsync(team, new { userId = unrelated.UserId, roleId = systemRole.RoleId }), HttpStatusCode.BadRequest, "HR cannot create System-scoped company membership");
        login(owner);
        await Status(await client.PutAsJsonAsync(team + $"/{ownerMembership.CompanyUserId}", new { roleId = hrRole.RoleId }), HttpStatusCode.BadRequest, "Owner cannot demote the last Owner");
        await Status(await client.PostAsJsonAsync(team, new { userId = unrelated.UserId, roleId = systemRole.RoleId }), HttpStatusCode.BadRequest, "Owner cannot assign System role through member creation");
        await Status(await client.PutAsJsonAsync(team + $"/{hrMembership.CompanyUserId}", new { roleId = systemRole.RoleId }), HttpStatusCode.BadRequest, "Owner cannot assign System role through member modification");
        var foreignMembership = await db.CompanyUsers.AsNoTracking().SingleAsync(c => c.UserId == foreignOwner.UserId && c.CompanyId == foreignCompany.CompanyId);
        await Status(await client.PutAsJsonAsync(team + $"/{foreignMembership.CompanyUserId}", new { roleId = hrRole.RoleId }), HttpStatusCode.NotFound, "member modification cannot cross company boundary");
        Check(!await db.CompanyUsers.AnyAsync(c => c.UserId == unrelated.UserId && c.CompanyId == company.CompanyId), "rejected member creations insert no rows");
        Check(await db.CompanyUsers.AnyAsync(c => c.CompanyUserId == hrMembership.CompanyUserId && c.RoleId == hrRole.RoleId), "rejected member modifications preserve role");

        // Hiring must work without introducing Employee management.
        Check(!await db.Roles.AnyAsync(r => r.RoleName == "Employee" && r.RoleScope == "Company"), "hiring baseline has no Company Employee role");
        async Task<string> HiringSnapshot()
        {
            var record = await db.Orders.AsNoTracking().Where(o => o.OrderId == application.OrderId)
                .Select(o => new { o.OrderStatus, o.HiredForJobId, o.HiredAt, o.Note }).SingleAsync();
            var memberships = await db.CompanyUsers.AsNoTracking().Where(c => c.CompanyId == company.CompanyId)
                .OrderBy(c => c.CompanyUserId).Select(c => new { c.CompanyUserId, c.UserId, c.RoleId }).ToArrayAsync();
            var notifications = await db.Notifications.CountAsync(n => n.OrderId == application.OrderId);
            return JsonSerializer.Serialize(new { record, memberships, notifications });
        }
        async Task<string> AccessSnapshot()
        {
            var memberships = await db.CompanyUsers.AsNoTracking().OrderBy(c => c.CompanyUserId)
                .Select(c => new { c.CompanyUserId, c.CompanyId, c.UserId, c.RoleId }).ToArrayAsync();
            var roles = await db.Roles.AsNoTracking().OrderBy(r => r.RoleId)
                .Select(r => new { r.RoleId, r.RoleName, r.RoleScope }).ToArrayAsync();
            var userRoles = await db.UserRoles.AsNoTracking().OrderBy(r => r.UserId).ThenBy(r => r.RoleId)
                .Select(r => new { r.UserId, r.RoleId, r.RevokedAt }).ToArrayAsync();
            return JsonSerializer.Serialize(new { memberships, roles, userRoles });
        }
        var before = await HiringSnapshot();
        var accessBefore = await AccessSnapshot();
        login(applicant);
        await Status(await client.PutAsJsonAsync($"/api/orders/company/{company.CompanyId}/orders/{application.OrderId}/hire", new { hiredForJobId = job.JobId }),
            HttpStatusCode.Forbidden, "applicant cannot perform company hiring transition");
        Check(before == await HiringSnapshot(), "unauthorized hiring leaves application, membership and notifications unchanged");
        login(owner);
        var notificationCount = await db.Notifications.CountAsync(n => n.OrderId == application.OrderId);
        await Status(await client.PutAsJsonAsync($"/api/orders/company/{company.CompanyId}/orders/{application.OrderId}/hire", new { hiredForJobId = job.JobId, note = "Synthetic hiring note" }),
            HttpStatusCode.NoContent, "authorized hiring succeeds without Employee role");
        var hired = await db.Orders.AsNoTracking().SingleAsync(o => o.OrderId == application.OrderId);
        Check(hired.OrderStatus == "Hired" && hired.HiredForJobId == job.JobId && hired.HiredAt != null && hired.Note == "Synthetic hiring note", "hiring status, job, date and note persisted");
        Check(accessBefore == await AccessSnapshot(), "successful hiring changes no memberships, roles or user-role assignments");
        Check(!await db.CompanyUsers.AnyAsync(c => c.UserId == applicant.UserId && c.CompanyId == company.CompanyId), "hired applicant is not automatically made a company member");
        Check(await db.Notifications.CountAsync(n => n.OrderId == application.OrderId) == notificationCount + 1, "successful hiring preserves applicant notification persistence");
        before = await HiringSnapshot();
        await Status(await client.PutAsJsonAsync($"/api/orders/company/{foreignCompany.CompanyId}/orders/{application.OrderId}/hire", new { hiredForJobId = job.JobId }),
            HttpStatusCode.Forbidden, "Owner cannot hire into a different company");
        Check(before == await HiringSnapshot(), "cross-company hiring failure leaves no partial changes");

        // Existing supported Owner additions/modifications still work after the restrictions.
        await Status(await client.PostAsJsonAsync(team, new { userId = unrelated.UserId, roleId = hrRole.RoleId }), HttpStatusCode.NoContent, "Owner can add a Company-scoped member");
        var added = await db.CompanyUsers.AsNoTracking().SingleAsync(c => c.UserId == unrelated.UserId && c.CompanyId == company.CompanyId);
        await Status(await client.PutAsJsonAsync(team + $"/{added.CompanyUserId}", new { roleId = ownerRole.RoleId }), HttpStatusCode.NoContent, "Owner can legitimately assign Owner through modification");
        await Status(await client.PostAsJsonAsync(team, new { userId = applicant.UserId, roleId = ownerRole.RoleId }), HttpStatusCode.NoContent, "Owner can legitimately assign Owner through creation");
        // Hiring must also preserve memberships created explicitly through team management.
        accessBefore = await AccessSnapshot();
        await Status(await client.PutAsJsonAsync($"/api/orders/company/{company.CompanyId}/orders/{application.OrderId}/hire", new { hiredForJobId = job.JobId }), HttpStatusCode.NoContent, "authorized hiring also works for an existing company member");
        Check(accessBefore == await AccessSnapshot(), "hiring preserves all explicitly assigned memberships and roles");
        login(applicant);
        using (var response = await client.GetAsync(route))
        {
            Check(response.IsSuccessStatusCode, "applicant workflow remains functional after company operations");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Check(json.RootElement.GetProperty("note").ValueKind == JsonValueKind.Null, "applicant response remains note-free even with company membership");
        }
    }
}
