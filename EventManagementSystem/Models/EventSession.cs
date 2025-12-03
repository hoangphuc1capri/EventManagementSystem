using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class EventSession
    {
        public int Id { get; set; }
        [Required]
        public string Title { get; set; } = string.Empty; // Tên phiên: "Keynote: Tương lai AI"
        public string? Description { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string? Location { get; set; } // Phòng họp cụ thể (nếu khác phòng chính)

        // Liên kết Sự kiện
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        // Liên kết Diễn giả (1 phiên có thể có 1 diễn giả chính)
        public int? SpeakerId { get; set; }
        [ForeignKey("SpeakerId")]
        public Speaker? Speaker { get; set; }
    }
}