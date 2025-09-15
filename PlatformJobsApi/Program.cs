using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Middlewares;
using PlatformJobsApi.Models;
using PlatformJobsApi.Options;
using PlatformJobsApi.Repositories;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services;
using PlatformJobsApi.Services.Auth;
using PlatformJobsApi.Services.Auth.Interfaces;
using PlatformJobsApi.Services.Interfaces;



var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// ✅ تمكين CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy => policy
            .WithOrigins("http://localhost:4200") // عنوان Angular
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

// ✅ إضافة Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// باقي الخدمات
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IJobService, JobService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddDbContext<PlatformJobsContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserRoleRepository, UserRoleRepository>();
builder.Services.AddScoped<ICompanyUserRepository, CompanyUserRepository>();
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
builder.Services.AddScoped<IJobRepository, JobRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IUserProfileRepository, UserProfileRepository>();
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();



builder.Services.Configure<PasswordResetOptions>(
    builder.Configuration.GetSection("PasswordReset"));



//  ModelState -> ApiResponse<string> مع 400
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        // استخرج كل رسائل الأخطاء
        var errors = context.ModelState
            .Where(kvp => kvp.Value!.Errors.Count > 0)
            .SelectMany(kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage))
            .ToList();

        var message = errors.Count == 1 ? errors[0] : string.Join(" | ", errors);
        var payload = ApiResponse<string>.Fail(message);

        return new BadRequestObjectResult(payload);
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "PlatformJobs API V1");
        c.RoutePrefix = "swagger"; // تجعل Swagger UI متاحًا على الجذر
    });
}

app.UseGlobalExceptionHandler();

app.UseHttpsRedirection();

// ✅ استخدم CORS قبل Authorization
app.UseCors("AllowFrontend");

app.UseAuthorization();

app.MapControllers();

app.Run();
