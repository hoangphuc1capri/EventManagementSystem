using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Team
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty; // VD: Đội Hổ Cáp
        public string? LogoUrl { get; set; }
        public string? CaptainName { get; set; } // Đội trưởng

        // Liên kết sự kiện
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        // (Nâng cao: Có thể thêm List<TeamMember> nếu cần quản lý từng cầu thủ)
    }
}