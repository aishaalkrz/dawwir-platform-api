using PlatformJobsApi.DTOs.UserProfile;

namespace PlatformJobsApi.DTOs.Common
{
    public sealed class ProfileIncompleteException : Exception
    {
        public ProfileCompletenessDto Payload { get; }
        public ProfileIncompleteException(ProfileCompletenessDto payload)
            : base("PROFILE_INCOMPLETE") => Payload = payload;
    }
}
