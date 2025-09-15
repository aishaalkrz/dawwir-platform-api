using System.ComponentModel.DataAnnotations;
namespace PlatformJobsApi.Helpers.Validation
{

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public class AllowedSizeRangeAttribute : ValidationAttribute
    {
        // نفس القيم المعتمدة في النظام
        private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
        {
            "1-10","11-50","51-200","201-500","501-1000","1000+","10000+"
        };

        public AllowedSizeRangeAttribute()
        {
            ErrorMessage = "SizeRange must be one of: 1-10, 11-50, 51-200, 201-500, 501-1000, 1000+, 10000+.";
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is null) return new ValidationResult(ErrorMessage);
            var str = value.ToString();
            if (string.IsNullOrWhiteSpace(str)) return new ValidationResult(ErrorMessage);
            return Allowed.Contains(str) ? ValidationResult.Success : new ValidationResult(ErrorMessage);
        }
    }
}
