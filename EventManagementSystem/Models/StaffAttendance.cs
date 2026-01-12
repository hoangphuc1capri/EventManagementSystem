using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class StaffAttendance
    {
        public int Id { get; set; }

        public DateTime CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; } // Cho phép null vì lúc mới check-in chưa có giờ ra

        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        // Liên kết
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public string StaffId { get; set; } = string.Empty;
        [ForeignKey("StaffId")]
        public AppUser? Staff { get; set; }
    }
}