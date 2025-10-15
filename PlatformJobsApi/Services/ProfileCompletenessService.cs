// Services/ProfileCompletenessService.cs
using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class ProfileCompletenessService : IProfileCompletenessService
    {
        private readonly IUserProfileRepository _repo;

        public ProfileCompletenessService(IUserProfileRepository repo)
        {
            _repo = repo;
        }

        public async Task<ProfileCompletenessDto> GetForUserAsync(int userId, CancellationToken ct = default)
        {
            // نجلب كل ما يلزم عبر الريبو لديك
            var user = await _repo.GetUserWithProfileAsync(userId); // يتضمن Profile (وإن لم يوجد → null)
            var skills = await _repo.GetUserSkillsAsync(userId);
            var langs = await _repo.GetUserLanguagesAsync(userId);

            var missing = new List<string>();

            // لو الملف غير مُنشأ أصلاً
            if (user?.UserProfile == null)
            {
                missing.Add("profile_not_created");
                // نُرجع نسبة 0% وباقي العناصر كناقص اختياريًا
                return new ProfileCompletenessDto
                {
                    UserId = userId,
                    Percent = 0,
                    CanApply = false,
                    Missing = missing
                };
            }

            // قواعد الاكتمال (عدّلها كما يناسبك)
            bool hasAddress = !string.IsNullOrWhiteSpace(user.UserProfile.AddressCountry)
                              || !string.IsNullOrWhiteSpace(user.UserProfile.AddressCity);
            bool hasResume = !string.IsNullOrWhiteSpace(user.UserProfile.ResumePath);
            bool hasEdu = !string.IsNullOrWhiteSpace(user.UserProfile.EducationLevel)
                              || !string.IsNullOrWhiteSpace(user.UserProfile.EducationField);

            int skillsCount = skills?.Count ?? 0;
            int langsCount = langs?.Count ?? 0;
            bool hasSkills = skillsCount >= 3;   // على الأقل 3 مهارات
            bool hasLangs = langsCount >= 1;   // على الأقل لغة واحدة

            if (!hasAddress) missing.Add("address");
            if (!hasResume) missing.Add("resume");
            if (!hasEdu) missing.Add("education");
            if (!hasSkills) missing.Add("skills_min_3");
            if (!hasLangs) missing.Add("languages_min_1");

            // احسب النسبة (6 قواعد بما فيها وجود الملف نفسه — لكن تجاوزناه بما أنه موجود)
            int totalRules = 5;
            int okRules = 0;
            if (hasAddress) okRules++;
            if (hasResume) okRules++;
            if (hasEdu) okRules++;
            if (hasSkills) okRules++;
            if (hasLangs) okRules++;

            int percent = (int)Math.Round(okRules * 100.0 / totalRules);

            return new ProfileCompletenessDto
            {
                UserId = userId,
                Percent = percent,
                CanApply = missing.Count == 0,
                Missing = missing
            };
        }

        public async Task EnsureCanApplyAsync(int userId, CancellationToken ct = default)
        {
            var dto = await GetForUserAsync(userId, ct);
            if (!dto.CanApply)
                throw new InvalidOperationException("PROFILE_INCOMPLETE");
        }
    }
}
