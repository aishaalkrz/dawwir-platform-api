using PlatformJobsApi.Models;
using AutoMapper;
namespace PlatformJobsApi.DTOs.Admin
{
    public class AdminMappingProfile : Profile
    {
        public AdminMappingProfile()
        {
            // Users
            CreateMap<User, AdminUserListItemDto>()
                .ForCtorParam("UserId", o => o.MapFrom(s => s.UserId))
                .ForCtorParam("FullName", o => o.MapFrom(s => s.FullName))
                .ForCtorParam("Email", o => o.MapFrom(s => s.Email))
                .ForCtorParam("IsActive", o => o.MapFrom(s => s.IsActive))
                .ForCtorParam("CreatedAt", o => o.MapFrom(s => s.CreatedAt))
                .ForCtorParam("NationalStatus", o => o.MapFrom(s => s.NationalStatus));

            CreateMap<User, AdminUserDetailDto>()
                .ForCtorParam("City", o => o.MapFrom(s => s.UserProfile!.AddressCity))
                .ForCtorParam("State", o => o.MapFrom(s => s.UserProfile!.AddressState))
                .ForCtorParam("Country", o => o.MapFrom(s => s.UserProfile!.AddressCountry))
                .ForCtorParam("LinkedinUrl", o => o.MapFrom(s => s.UserProfile!.LinkedinUrl))
                .ForCtorParam("GithubUrl", o => o.MapFrom(s => s.UserProfile!.GithubUrl))
                .ForCtorParam("DesiredSalaryMin", o => o.MapFrom(s => s.UserProfile!.SalaryMin));

            // Companies
            CreateMap<Company, AdminCompanyListItemDto>()
                .ForCtorParam("AverageRating", o => o.MapFrom(_ => 0d))   // احسبها في Query بالـ AVG من CompanyReviews
                .ForCtorParam("ReviewsCount", o => o.MapFrom(_ => 0))     // احسبها في Query
                .ForCtorParam("JobsCount", o => o.MapFrom(s => s.Jobs.Count));

            CreateMap<CompanyUser, AdminCompanyMemberDto>()
                .ForCtorParam("UserId", o => o.MapFrom(s => s.UserId))
                .ForCtorParam("FullName", o => o.MapFrom(s => s.User.FullName))
                .ForCtorParam("Email", o => o.MapFrom(s => s.User.Email))
                .ForCtorParam("RoleName", o => o.MapFrom(s => s.Role.RoleName));

            CreateMap<JobSkill, AdminJobSkillDto>()
                .ForCtorParam("SkillName", o => o.MapFrom(s => s.Skill.SkillName));

            // Jobs
            CreateMap<Job, AdminJobListItemDto>()
                .ForCtorParam("CompanyName", o => o.MapFrom(s => s.Company.CompanyName))
                .ForCtorParam("OrdersCount", o => o.MapFrom(s => s.Orders.Count));

            // Orders
            CreateMap<Order, AdminOrderListItemDto>()
                .ForCtorParam("CompanyName", o => o.MapFrom(s => s.Job.Company.CompanyName))
                .ForCtorParam("JobTitle", o => o.MapFrom(s => s.Job.Title))
                .ForCtorParam("CandidateName", o => o.MapFrom(s => s.User.FullName))
                .ForCtorParam("CandidateEmail", o => o.MapFrom(s => s.User.Email));
        }
    }
}