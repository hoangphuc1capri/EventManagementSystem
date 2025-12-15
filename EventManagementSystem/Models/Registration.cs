using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Registration
    {
        public int Id { get; set; }
        public DateTime RegisterDate { get; set; } = DateTime.Now;
        public string Status { get; set; } = "Pending";
        public string? TicketCode { get; set; } // Cho phép null lúc mới tạo

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public string UserId { get; set; } = null!;
        [ForeignKey("UserId")]
        public AppUser? User { get; set; }

        // Thêm dòng này: Người này đi xe nào?
        public int? VehicleId { get; set; }
        [ForeignKey("VehicleId")]
        public Vehicle? Vehicle { get; set; }
        public bool HasAgreedToSafetyRules { get; set; } = false;
        // Liên kết với Đội (Nếu là VĐV thi đấu)
        public int? TeamId { get; set; }
        [ForeignKey("TeamId")]
        public Team? Team { get; set; }

        public int? TicketTypeId { get; set; }
        [ForeignKey("TicketTypeId")]
        public TicketType? TicketType { get; set; }
        public int? SeatId { get; set; } // Null nếu là vé đứng
        [ForeignKey("SeatId")]
        public Seat? Seat { get; set; }
        // Helper property để xác định vai trò
        public bool IsAthlete => TeamId.HasValue;

    }
}