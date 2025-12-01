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

        // Giao cho ai?
        public string? AssigneeId { get; set; }
        [ForeignKey("AssigneeId")]
        public AppUser? Assignee { get; set; }

        // Thuộc sự kiện nào?
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public string Phase { get; set; } = "PreEvent"; // PreEvent, DuringEvent, PostEvent
        public string? ReportContent { get; set; } // Nội dung báo cáo
        public DateTime? CompletedAt { get; set; } // Thời gian hoàn thành

        public int? PerformanceRating { get; set; } // 1-5 sao
        public string? ManagerComment { get; set; } // Nhận xét của quản lý
    }
}