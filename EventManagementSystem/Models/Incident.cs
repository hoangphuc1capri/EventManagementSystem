using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Incident
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty; // Tiêu đề: Hỏng Mic, Khách ngất...

        [Required]
        public string Description { get; set; } = string.Empty;

        public string Severity { get; set; } = "Low"; // Mức độ: Low, Medium, High, Critical

        public DateTime ReportedTime { get; set; } = DateTime.Now;

        public bool IsResolved { get; set; } = false; // Đã giải quyết chưa?
        public string? ResolutionNotes { get; set; } // Ghi chú cách giải quyết

        // Liên kết sự kiện
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        // Người báo cáo (Staff)
        public string ReportedByUserId { get; set; } = string.Empty;
        [ForeignKey("ReportedByUserId")]
        public AppUser? ReportedByUser { get; set; }
    }
}