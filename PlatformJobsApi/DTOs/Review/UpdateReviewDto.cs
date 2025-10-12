using System.ComponentModel.DataAnnotations;

namespace PlatformJobsApi.DTOs.Review
{
    public class UpdateReviewDto
    {
        public int ReviewId { get; set; }

        [Range(1, 5, ErrorMessage = "التقييم يجب أن يكون بين 1 و 5")]
        public int Rating { get; set; }

        [MaxLength(2000, ErrorMessage = "النص يجب ألا يتجاوز 2000 حرف")]
        public string? ReviewText { get; set; }
    }
}
