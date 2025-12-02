using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Feedback
    {
        public int Id { get; set; }

        // 1. Tiêu chí Hài lòng chung (Cũ) -> Đổi tên thành OverallRating cho rõ
        [Range(1, 5)]
        public int OverallRating { get; set; }

        // 2. Nội dung chương trình
        [Range(1, 5)]
        public int ContentRating { get; set; }

        // 3. Thời lượng/Thời gian
        [Range(1, 5)]
        public int TimeRating { get; set; }

        // 4. Chất lượng tổ chức
        [Range(1, 5)]
        public int OrganizationRating { get; set; }

        public string? Comment { get; set; } // Cho phép null nếu lười viết
        public DateTime SubmittedAt { get; set; } = DateTime.Now;

        // Quan hệ
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public string UserId { get; set; } = string.Empty;
        [ForeignKey("UserId")]
        public AppUser? User { get; set; }

        // Thuộc tính tính toán: Điểm trung bình của 1 feedback này
        [NotMapped]
        public double AverageScore => (OverallRating + ContentRating + TimeRating + OrganizationRating) / 4.0;
        public string? Sentiment { get; set; } // Positive, Negative, Neutral
    }
}