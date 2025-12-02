using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class TaskItem
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }

        public DateTime Deadline { get; set; }

        public string Status { get; set; } = "Pending"; // Pending, InProgress, Done

        // Thuộc sự kiện nào?
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public string Phase { get; set; } = "PreEvent"; // PreEvent, DuringEvent, PostEvent
        public ICollection<TaskAssignment> TaskAssignments { get; set; } = new List<TaskAssignment>();

        // Các thông tin báo cáo giữ nguyên
        public string? ReportContent { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int? PerformanceRating { get; set; }
        public string? ManagerComment { get; set; }
    }
}