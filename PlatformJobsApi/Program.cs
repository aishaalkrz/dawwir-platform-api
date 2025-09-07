using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Repositories;
using PlatformJobsApi.Services.Auth.Interfaces;
using PlatformJobsApi.Services.Auth;
using PlatformJobsApi.Middlewares;
using PlatformJobsApi.Services.Interfaces;
using PlatformJobsApi.Services;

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
