using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PlatformJobsApi.Auth;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Admin;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Hubs;
using PlatformJobsApi.Middlewares;
using PlatformJobsApi.Repositories;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services;
using PlatformJobsApi.Services.Auth;
using PlatformJobsApi.Services.Auth.Interfaces;
using PlatformJobsApi.Services.Files;
using PlatformJobsApi.Services.Interfaces;
using PlatformJobsApi.Services.Realtime;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

if (args.Length > 0 && args[0].StartsWith("provision", StringComparison.OrdinalIgnoreCase))
{
    if (args[0] is not ("provision-demo" or "provision-admin"))
    {
        Console.Error.WriteLine("Unknown provisioning command.");
        Environment.ExitCode = 1;
        return;
    }
    Environment.ExitCode = await PlatformJobsApi.Tools.AccountProvisioning.RunAsync(args);
    return;
}

var builder = WebApplication.CreateBuilder(args);

// ================ Controllers ================
builder.Services.AddControllers()
    .AddSafeModelState();

builder.Services.AddSecurityRateLimits(builder.Configuration);

// ================ CORS ================
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy => policy
        .WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

// ================ Swagger (JWT) ================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "PlatformJobs API", Version = "v1" });

    var jwtSecurityScheme = new OpenApiSecurityScheme
    {
        Scheme = "bearer",
        BearerFormat = "JWT",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Description = "أدخل التوكن فقط بدون Bearer. مثال: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
        Reference = new OpenApiReference
        {
            Id = JwtBearerDefaults.AuthenticationScheme,
            Type = ReferenceType.SecurityScheme
        }
    };

    c.AddSecurityDefinition(jwtSecurityScheme.Reference.Id, jwtSecurityScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { jwtSecurityScheme, Array.Empty<string>() }
    });
});

// ================ Auth: JWT ================
builder.Services.AddHttpContextAccessor();

// مهم: فك خرائط المطابقة الافتراضية للكلَيمز
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();
JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;
        var keyStr = builder.Configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("JWT Key is missing (Jwt:Key).");

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyStr)),
            ValidateLifetime = true,                 // ← مهم
            ClockSkew = TimeSpan.FromMinutes(2),     // ← قلل الانحراف
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role
        };

        // السماح بتمرير التوكن عبر query لاتصال SignalR
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context => context.HttpContext.RequestServices
                .GetRequiredService<AccountTokenValidator>().ValidateAsync(context),
            OnMessageReceived = context =>
            {
                var path = context.HttpContext.Request.Path;
                if (path.StartsWithSegments("/hubs/notifications"))
                {
                    var accessToken = context.Request.Query["access_token"];
                    if (!string.IsNullOrWhiteSpace(accessToken))
                        context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

// ================ Authorization Policies ================
builder.Services.AddSingleton<IAuthorizationHandler, CompanyRoleHandler>();

builder.Services.AddAuthorization(options =>
{
    // سياسة الإدمن النظامي
    options.AddPolicy("RequireSystemAdmin", policy =>
        policy.RequireAssertion(ctx =>
            ctx.User.HasClaim(ClaimTypes.Role, "system:Admin")
        ));

    // سياسة مديري الشركة: فقط Owner/Recruiter/HR (عندك requirement/handler جاهزين)
    options.AddPolicy("CompanyManagerOnly", policy =>
        policy.Requirements.Add(new CompanyRoleRequirement(new[] { "Owner", "Recruiter", "HR" }, routeKey: "companyId")));
});

// ================ DB Context ================
builder.Services.AddDbContext<PlatformJobsContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);


// ================ SignalR ================
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationConnections>();
builder.Services.AddScoped<ProtectedNotificationSender>();

// ================ Repos & Services ================
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<AccountTokenValidator>();
builder.Services.AddScoped<IJobService, JobService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<ProfileFileStore>();
builder.Services.AddScoped<ProfileAccess>();
builder.Services.AddScoped<ICompanyService, CompanyService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ISkillService, SkillService>();
builder.Services.AddScoped<IJobCategoryService, JobCategoryService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddSingleton<ISavedJobsAccessor, SavedJobsCookieAccessor>();
builder.Services.AddHostedService<ExpireJobsService>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserRoleRepository, UserRoleRepository>();
builder.Services.AddScoped<ICompanyUserRepository, CompanyUserRepository>();
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
builder.Services.AddScoped<IJobRepository, JobRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IUserProfileRepository, UserProfileRepository>();
builder.Services.AddScoped<ISkillRepository, SkillRepository>();
builder.Services.AddScoped<IJobCategoryRepository, JobCategoryRepository>();
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IRealtimeNotifier, RealtimeNotifier>();

// Admin layer
builder.Services.AddScoped<IAdminUserRepository, AdminUserRepository>();
builder.Services.AddScoped<IAdminCompanyRepository, AdminCompanyRepository>();
builder.Services.AddScoped<IAdminJobRepository, AdminJobRepository>();
builder.Services.AddScoped<IAdminOrderRepository, AdminOrderRepository>();
builder.Services.AddScoped<IAdminReviewRepository, AdminReviewRepository>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IAdminDashboardRepository, AdminDashboardRepository>();

builder.Services.AddScoped<IAdminTimeSeriesRepository, AdminTimeSeriesRepository>();
// Program.cs أو Startup.cs
builder.Services.AddScoped<IProfileCompletenessService, ProfileCompletenessService>();



builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<AdminMappingProfile>();
}, typeof(Program).Assembly);

var app = builder.Build();

// ================ Pipeline ================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "PlatformJobs API V1");
        c.RoutePrefix = "swagger";
    });
}
app.UseMiddleware<ExceptionMiddleware>();
app.UseHttpsRedirection();
// Legacy private resumes remain on disk, but are never served as public static files.
app.Use(ProfileFileStore.BlockLegacyStaticAccess);
app.UseStaticFiles();
app.UseRouting();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

// app.UseGlobalExceptionHandler();

app.MapControllers();

// SignalR
app.MapHub<NotificationsHub>("/hubs/notifications", options => options.CloseOnAuthenticationExpiration = true);

app.Run();
