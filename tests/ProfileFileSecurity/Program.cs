using PlatformJobsApi.Middlewares;
using PlatformJobsApi.Services.Realtime;
using PlatformJobsApi.Services.Auth;
using PlatformJobsApi.Services.Auth.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PdfSharp.Pdf;
using PlatformJobsApi.Controllers;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services;
using PlatformJobsApi.Services.Files;
using PlatformJobsApi.Services.Interfaces;
using SkiaSharp;

// Explicit, isolated integration harness. No default/production connection fallback.
if (args.Length != 4 || args[0] != "--confirm-server" || args[2] != "--confirm-database" || args[3] != "Dawwir_Test")
    throw new InvalidOperationException("Use --confirm-server SERVER --confirm-database Dawwir_Test; supply DW52_TEST_CONNECTION securely.");
var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("DW52_TEST_CONNECTION"));
if (connection.InitialCatalog != "Dawwir_Test" || connection.DataSource != args[1] || connection.AttachDBFilename.Length != 0)
    throw new InvalidOperationException("Test server/database confirmation mismatch.");
var temporary = Path.Combine(Path.GetTempPath(), "dawwir-dw52-" + Guid.NewGuid().ToString("N"));
var webroot = Path.Combine(temporary, "wwwroot");
Directory.CreateDirectory(Path.Combine(webroot, "uploads", "resumes"));
var sentinel = Path.Combine(temporary, "sentinel.txt");
await File.WriteAllTextAsync(sentinel, "preserve");
await File.WriteAllTextAsync(Path.Combine(webroot, "uploads", "resumes", "legacy.pdf"), "legacy fixture");
var securityReadFailures = new SecurityReadFailureInterceptor();
var accountWriteFailures = new AccountWriteFailureInterceptor();
await using var db = new PlatformJobsContext(new DbContextOptionsBuilder<PlatformJobsContext>().UseSqlServer(connection.ConnectionString).AddInterceptors(securityReadFailures, accountWriteFailures).Options);
await db.Database.OpenConnectionAsync();
await using (var check = db.Database.GetDbConnection().CreateCommand())
{
    check.CommandText = "SELECT DB_NAME()";
    if ((string?)await check.ExecuteScalarAsync() != "Dawwir_Test") throw new InvalidOperationException("Wrong test database.");
}
await PasswordResetTransactionChecks.ConcurrentAsync(connection.ConnectionString);
await RateLimitErrorChecks.RunAsync(connection.ConnectionString);
await using var transaction = await db.Database.BeginTransactionAsync();
var initialUsers = await db.Users.CountAsync();
var initialOrders = await db.Orders.CountAsync();
var suffix = Guid.NewGuid().ToString("N");
User Fixture(string name) => new() { FullName = "DW52 " + name, Email = name + suffix + "@example.invalid",
    NationalNumber = "999" + RandomNumberGenerator.GetInt32(10000000,100000000), IsActive = true,
    NationalStatus = "Not Required", CreatedAt = DateTime.UtcNow,
    PasswordHash = new PasswordHasher<User>().HashPassword(null!, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))),
    UserProfile = new UserProfile { EmploymentStatus = "Not Set", AddressCountry = "Synthetic", EducationLevel = "Synthetic", CreatedAt = DateTime.UtcNow } };
var seeker = Fixture("seeker"); var other = Fixture("other"); var manager = Fixture("manager"); var outsider = Fixture("outsider");
db.Users.AddRange(seeker,other,manager,outsider);
var company = new Company { CompanyName="DW52 "+suffix,Email=suffix+"@example.invalid",SizeRange="1-10",CompanyStatus="Active" };
var foreignCompany = new Company { CompanyName="DW52 other "+suffix,Email="other"+suffix+"@example.invalid",SizeRange="1-10",CompanyStatus="Active" };
db.Companies.AddRange(company,foreignCompany); await db.SaveChangesAsync();
var ownerRole=await db.Roles.SingleAsync(r=>r.RoleName=="Owner" && r.RoleScope=="Company");
db.CompanyUsers.AddRange(new CompanyUser { UserId=manager.UserId,CompanyId=company.CompanyId,RoleId=ownerRole.RoleId,CreatedAt=DateTime.UtcNow },
    new CompanyUser { UserId=outsider.UserId,CompanyId=foreignCompany.CompanyId,RoleId=ownerRole.RoleId,CreatedAt=DateTime.UtcNow });
var job=new Job { CompanyId=company.CompanyId,Title="Synthetic",ExperienceLevel="Entry",JobType="Full-time",JobStatus="Open",EducationLevel="Synthetic",PostedAt=DateTime.UtcNow };
db.Jobs.Add(job); await db.SaveChangesAsync();

var jwtSecret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
var key = Encoding.UTF8.GetBytes(jwtSecret);
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath=temporary,WebRootPath=webroot,EnvironmentName="Production" });
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MemoryBufferThreshold = 21 * 1024 * 1024);
builder.Logging.ClearProviders(); // Never log fixture requests, credentials or database row values.
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Configuration["ProfileFiles:PrivateRoot"] = Path.Combine(temporary,"private");
builder.Configuration["Jwt:Key"] = jwtSecret;
builder.Configuration["Jwt:Issuer"] = "DW52";
builder.Configuration["Jwt:Audience"] = "DW52";
builder.Services.AddSingleton(db);
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<AccountTokenValidator>();
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
builder.Services.AddScoped<IEmailService, NoSecurityTestEmail>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IAdminUserRepository, AdminUserRepository>();
builder.Services.AddScoped<IAdminDashboardRepository, AdminDashboardRepository>();
builder.Services.AddScoped<IAdminCompanyRepository, AdminCompanyRepository>();
builder.Services.AddScoped<IAdminJobRepository, AdminJobRepository>();
builder.Services.AddScoped<IAdminOrderRepository, AdminOrderRepository>();
builder.Services.AddScoped<IAdminReviewRepository, AdminReviewRepository>();
builder.Services.AddScoped<IAdminTimeSeriesRepository, AdminTimeSeriesRepository>();
builder.Services.AddScoped<IUserProfileRepository,UserProfileRepository>();
builder.Services.AddScoped<IUserProfileService,UserProfileService>();
builder.Services.AddScoped<IProfileCompletenessService,ProfileCompletenessService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<ICompanyUserRepository, CompanyUserRepository>();
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserRoleRepository, UserRoleRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<ICompanyService, CompanyService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, PlatformJobsApi.Auth.CompanyRoleHandler>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationConnections>();
builder.Services.AddScoped<ProtectedNotificationSender>();
builder.Services.AddScoped<IRealtimeNotifier, RealtimeNotifier>();
builder.Services.AddScoped<ProfileFileStore>(); builder.Services.AddScoped<ProfileAccess>();
// Regression suite exercises many requests; dedicated DW57 host verifies low budgets separately.
foreach (var policy in new[] { "Login", "Registration", "Recovery", "Reset", "Upload", "UploadIp" })
    builder.Configuration[$"SecurityRateLimits:{policy}:PermitLimit"] = "100000";
builder.Services.AddSecurityRateLimits(builder.Configuration);
builder.Services.AddControllers().AddApplicationPart(typeof(UserProfileController).Assembly);
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>
{
    o.MapInboundClaims=false;
    o.IncludeErrorDetails=false;
    o.Events = new JwtBearerEvents { OnTokenValidated = context => context.HttpContext.RequestServices.GetRequiredService<AccountTokenValidator>().ValidateAsync(context) };
    o.TokenValidationParameters=new TokenValidationParameters { ValidateIssuer=true,ValidIssuer="DW52",ValidateAudience=true,ValidAudience="DW52",
        ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(key),ValidateLifetime=true,NameClaimType=ClaimTypes.NameIdentifier,RoleClaimType=ClaimTypes.Role };
});
builder.Services.AddAuthorization(o => o.AddPolicy("CompanyManagerOnly", policy =>
    policy.Requirements.Add(new PlatformJobsApi.Auth.CompanyRoleRequirement(new[] { "Owner", "Recruiter", "HR" }, routeKey: "companyId"))));
await using var app=builder.Build();
app.UseMiddleware<PlatformJobsApi.Middlewares.ExceptionMiddleware>(); app.Use(ProfileFileStore.BlockLegacyStaticAccess); app.UseStaticFiles(); app.UseRouting(); app.UseAuthentication(); app.UseRateLimiter(); app.UseAuthorization(); app.MapControllers();
app.MapHub<PlatformJobsApi.Hubs.NotificationsHub>("/hubs/notifications", o => o.CloseOnAuthenticationExpiration = true);
await app.StartAsync();
var address=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
using var client=new HttpClient { BaseAddress=new Uri(address),Timeout=TimeSpan.FromSeconds(20) };
void Login(User? user)
{
    client.DefaultRequestHeaders.Authorization=null;
    if(user==null)return;
    var stamp = db.Users.AsNoTracking().Where(u => u.UserId == user.UserId).Select(u => u.SecurityStamp).Single();
    var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.UserId.ToString()), new("sub", user.UserId.ToString()), new(AccountTokenValidator.StampClaim, stamp.ToString("D")) };
    claims.AddRange(db.CompanyUsers.AsNoTracking().Where(c => c.UserId == user.UserId && c.Role.RoleScope == "Company")
        .Select(c => new { c.CompanyId, c.Role.RoleName }).ToList()
        .Select(c => new Claim(ClaimTypes.Role, $"company:{c.CompanyId}:{c.RoleName}")));
    var token=new JwtSecurityToken("DW52","DW52",claims,expires:DateTime.UtcNow.AddMinutes(5),signingCredentials:new SigningCredentials(new SymmetricSecurityKey(key),SecurityAlgorithms.HmacSha256));
    client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",new JwtSecurityTokenHandler().WriteToken(token));
}
void Assert(bool condition,string label) { if(!condition)throw new Exception("FAIL: "+label); Console.WriteLine("PASS: "+label); }
async Task Status(HttpResponseMessage response,HttpStatusCode expected,string label)
{ using(response) { Assert(response.StatusCode==expected,label+" ["+(int)response.StatusCode+"]"); await response.Content.ReadAsByteArrayAsync(); } }
async Task<HttpResponseMessage> Upload(string route,byte[] bytes,string name,string type="application/octet-stream")
{
    using var form=new MultipartFormDataContent(); var content=new ByteArrayContent(bytes); content.Headers.ContentType=new MediaTypeHeaderValue(type);
    form.Add(content,"file",name); return await client.PostAsync(route,form);
}
byte[] Pdf(bool active=false)
{
    using var document=new PdfDocument(); document.AddPage();
    if(active)document.Pages[0].Elements["/AA"]=new PdfDictionary(document);
    using var stream=new MemoryStream(); document.Save(stream,false); return stream.ToArray();
}
byte[] Docx(bool active=false)
{
    using var stream=new MemoryStream();
    using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,true))
    {
        foreach(var (name,content) in new[]{("[Content_Types].xml","<Types xmlns='http://schemas.openxmlformats.org/package/2006/content-types'><Override PartName='/word/document.xml' ContentType='application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml'/></Types>"),
            ("_rels/.rels","<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'><Relationship Id='rId1' Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument' Target='word/document.xml'/></Relationships>"),
            ("word/document.xml","<w:document xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'><w:body><w:p><w:r><w:t>Synthetic</w:t></w:r></w:p>"+(active?"<w:altChunk/>":"")+"</w:body></w:document>")})
        {using var writer=new StreamWriter(zip.CreateEntry(name).Open());writer.Write(content);}
    }
    return stream.ToArray();
}
try
{
    var pdf=Pdf(); var docx=Docx();
    using var bitmap=new SKBitmap(8,8); bitmap.Erase(SKColors.Blue); using var image=SKImage.FromBitmap(bitmap); using var pngData=image.Encode(SKEncodedImageFormat.Png,100); var png=pngData.ToArray();
    foreach(var path in new[]{"../sentinel.txt","/sentinel.txt",@"C:\sentinel.txt",@"\\host\share\file.pdf","/api/resumes/1/../../sentinel.pdf","/api/resumes/1/"+new string('a',32)+".pdf\n"})
        Assert(!ProfileFileStore.TryParse(path,out _,out _),"untrusted path rejected");
    var mutations=new[]{(HttpMethod.Put,$"/api/profiles/{other.UserId}/resume",(object)new {resumePath="../sentinel.txt"}),
        (HttpMethod.Post,$"/api/profiles/{other.UserId}/skills",new {skillId=1,proficiency=1,yearsExperience=1}),
        (HttpMethod.Delete,$"/api/profiles/{other.UserId}/skills/1",new {}),
        (HttpMethod.Post,$"/api/profiles/{other.UserId}/languages",new {language="Synthetic"}),
        (HttpMethod.Delete,$"/api/profiles/{other.UserId}/languages/Synthetic",new {})};
    foreach(var (method,url,body) in mutations)
    {
        Login(null); using var anon=new HttpRequestMessage(method,url){Content=JsonContent.Create(body)};
        await Status(await client.SendAsync(anon),HttpStatusCode.Unauthorized,"anonymous mutation rejected");
        Login(seeker); using var cross=new HttpRequestMessage(method,url){Content=JsonContent.Create(body)};
        await Status(await client.SendAsync(cross),HttpStatusCode.Forbidden,"cross-user mutation rejected");
    }
    Login(null); await Status(await client.PutAsJsonAsync("/api/profiles/me",new {bio="Synthetic"}),HttpStatusCode.Unauthorized,"anonymous profile update rejected");
    foreach(var kind in new[]{"photo","resume"})
    {
        Login(null); await Status(await Upload($"/api/profiles/{seeker.UserId}/{kind}-upload",pdf,"resume.pdf"),HttpStatusCode.Unauthorized,"anonymous upload rejected");
        Login(other); await Status(await Upload($"/api/profiles/{seeker.UserId}/{kind}-upload",pdf,"resume.pdf"),HttpStatusCode.Forbidden,"cross-user upload rejected before file processing");
    }
    Login(null); var publicProfile=await client.GetStringAsync($"/api/profiles/{seeker.UserId}");
    using(var json=JsonDocument.Parse(publicProfile))
    {
        var data=json.RootElement.GetProperty("data");
        Assert(!data.TryGetProperty("email",out _)&&!data.TryGetProperty("dateOfBirth",out _)&&!data.TryGetProperty("resumePath",out _)&&!data.TryGetProperty("salaryMin",out _)&&!data.TryGetProperty("addressCountry",out _),"public DTO excludes private properties");
    }
    await Status(await client.GetAsync("/uploads/resumes/legacy.pdf"),HttpStatusCode.NotFound,"legacy static resume blocked");
    Login(seeker); await Status(await client.PutAsJsonAsync("/api/profiles/me",new {bio="Updated synthetic profile",addressCountry="Synthetic",educationLevel="Synthetic"}),HttpStatusCode.OK,"valid own profile update");
    await Status(await client.PostAsJsonAsync($"/api/profiles/{seeker.UserId}/languages",new{language="Synthetic"}),HttpStatusCode.OK,"valid own language update");
    var skillId=await db.Skills.Select(s=>s.SkillId).FirstAsync();
    await Status(await client.PostAsJsonAsync($"/api/profiles/{seeker.UserId}/skills",new{skillId,proficiency=1,yearsExperience=1}),HttpStatusCode.OK,"valid own skill update");
    await Status(await Upload($"/api/profiles/{seeker.UserId}/photo-upload",png,"image.png","image/png"),HttpStatusCode.OK,"decoded own photo upload");
    var secondSkill = await db.Skills.Where(s=>s.SkillId!=skillId).Select(s=>s.SkillId).FirstAsync();
    await Status(await client.PostAsJsonAsync($"/api/profiles/{seeker.UserId}/skills",new {skillId=secondSkill,proficiency=1,yearsExperience=1}),HttpStatusCode.OK,"second own skill preserves application prerequisites");
    using var uploaded=await Upload($"/api/profiles/{seeker.UserId}/resume-upload",pdf,"resume.pdf","application/pdf");
    Assert(uploaded.IsSuccessStatusCode,"valid own PDF upload");
    using var uploadJson=JsonDocument.Parse(await uploaded.Content.ReadAsStringAsync()); var reference=uploadJson.RootElement.GetProperty("data").GetProperty("url").GetString()!;
    Assert(!reference.StartsWith("/uploads/") && File.Exists(app.Services.GetRequiredService<ProfileFileStore>().Resolve(seeker.UserId,reference)),"resume stored outside public webroot using server identifier");
    foreach(var path in new[]{"../sentinel.txt",@"C:\sentinel.txt","/uploads/resumes/legacy.pdf",reference.Replace($"/{seeker.UserId}/",$"/{other.UserId}/")})
        await Status(await client.PutAsJsonAsync($"/api/profiles/{seeker.UserId}/resume",new{resumePath=path}),HttpStatusCode.BadRequest,"invalid/rooted/traversal/unowned path rejected");
    Login(null); await Status(await client.GetAsync(reference),HttpStatusCode.Unauthorized,"anonymous private resume denied");
    Login(other); await Status(await client.GetAsync(reference),HttpStatusCode.NotFound,"cross-user resume denied");
    Login(manager); await Status(await client.GetAsync(reference),HttpStatusCode.NotFound,"company without relevant application denied");
    Login(other);
    await Status(await client.PostAsJsonAsync("/api/orders",new {jobId=job.JobId,resumePath=reference}),HttpStatusCode.BadRequest,"application cannot attach another user's resume");
    Login(seeker);
    await Status(await client.PostAsJsonAsync("/api/orders",new {jobId=job.JobId,resumePath=reference,coverLetter="Synthetic"}),HttpStatusCode.Created,"legitimate job-seeker application workflow");
    var order = await db.Orders.SingleAsync(o=>o.UserId==seeker.UserId && o.JobId==job.JobId);
    foreach(var user in new[]{seeker,manager})
    {
        Login(user); using var response=await client.GetAsync(reference);
        Assert(response.IsSuccessStatusCode && response.Headers.CacheControl?.NoStore==true && response.Headers.GetValues("X-Content-Type-Options").Single()=="nosniff" && response.Content.Headers.ContentDisposition?.DispositionType=="attachment","authorized owner/company download with safe headers");
        await Status(await client.GetAsync($"/api/resumes/application/{order.OrderId}"),HttpStatusCode.OK,"application-based authorized download");
        await Status(await client.GetAsync($"/api/resumes/profile/{seeker.UserId}"),HttpStatusCode.OK,"profile-based authorized download used by frontend");
        await Status(await client.GetAsync($"/api/profiles/{seeker.UserId}"),HttpStatusCode.OK,"authorized private profile remains available");
    }
    Login(outsider); await Status(await client.GetAsync($"/api/resumes/application/{order.OrderId}"),HttpStatusCode.NotFound,"other company denied");
    Login(seeker); await Status(await Upload("/api/uploads/resume",docx,"resume.docx"),HttpStatusCode.OK,"valid DOCX upload via compatible application endpoint");
    foreach(var (bytes,name) in new[]{(Encoding.UTF8.GetBytes("<script>active</script>"),"resume.html"),(png,"fake.pdf"),(pdf,"fake.docx"),(Pdf(true),"active.pdf"),(Docx(true),"active.docx"),(pdf,"legacy.doc"),(pdf,"legacy.rtf"),(new byte[FileContentValidator.ResumeLimit+1],"big.pdf")})
        await Status(await Upload("/api/uploads/resume",bytes,name),HttpStatusCode.BadRequest,"invalid/disguised/active/oversized resume rejected");
    await Status(await Upload($"/api/profiles/{seeker.UserId}/photo-upload",pdf,"fake.png","image/png"),HttpStatusCode.BadRequest,"disguised image rejected");
    await Status(await Upload($"/api/profiles/{seeker.UserId}/photo-upload",new byte[FileContentValidator.ImageLimit+1],"big.png","image/png"),HttpStatusCode.BadRequest,"oversized profile image rejected");
    // A hostile legacy DB path must never be passed to deletion when replaced.
    db.ChangeTracker.Clear(); var profile=await db.UserProfiles.SingleAsync(p=>p.UserId==seeker.UserId); profile.ResumePath="../sentinel.txt"; await db.SaveChangesAsync();
    await Status(await client.GetAsync($"/api/resumes/profile/{seeker.UserId}"),HttpStatusCode.Conflict,"untrusted legacy reference requires migration");
    await Status(await Upload($"/api/profiles/{seeker.UserId}/resume-upload",pdf,"replacement.pdf"),HttpStatusCode.OK,"valid replacement without old-file deletion");
    Assert(File.Exists(sentinel) && File.Exists(Path.Combine(webroot,"uploads","resumes","legacy.pdf")),"existing and outside files never deleted");
    Console.WriteLine("ALL DW-5.2 TARGETED CHECKS PASSED");
    await ApplicationCompanySecurityChecks.RunAsync(client, db, Login, seeker, other, manager, outsider, company, foreignCompany, job);
    Console.WriteLine("ALL DW-5.3 TARGETED CHECKS PASSED");
    await JwtAccountSecurityChecks.RunAsync(client, db, app.Services, key, securityReadFailures);
    await SignalRSecurityChecks.RunAsync(client, db, app.Services, key, securityReadFailures);
    await PasswordResetTransactionChecks.RunAsync(client, db, accountWriteFailures);
}
finally
{
    await app.StopAsync();
    await transaction.RollbackAsync(); db.ChangeTracker.Clear();
    Assert(await db.Users.CountAsync()==initialUsers && await db.Orders.CountAsync()==initialOrders,"test fixture rows rolled back");
    // Do not delete even temporary uploads automatically. The printed root contains synthetic test files only.
    Console.WriteLine("Synthetic test artifacts preserved at: "+temporary);
}
