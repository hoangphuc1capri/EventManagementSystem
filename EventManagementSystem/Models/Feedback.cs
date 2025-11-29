using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Feedback
    {
        public int Id { get; set; }

        [Range(1, 5, ErrorMessage = "Vui lòng chọn số sao từ 1 đến 5")]
        public int Rating { get; set; } // 1 - 5 sao

        [Required(ErrorMessage = "Vui lòng nhập nội dung đánh giá")]
        public string Comment { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; } = DateTime.Now;

        // Quan hệ
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public string UserId { get; set; } = null!; 
        [ForeignKey("UserId")]
        public AppUser? User { get; set; }
    }
}