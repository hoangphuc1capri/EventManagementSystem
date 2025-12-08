using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Sponsor
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty; // Tên nhà tài trợ (VD: Vinamilk)

        public string? ContactInfo { get; set; } // Email/SĐT người đại diện
        public string? LogoUrl { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Amount { get; set; } // Số tiền tài trợ

        public string SponsorshipType { get; set; } = "Cash"; // Cash (Tiền mặt) hoặc In-Kind (Hiện vật)

        public bool IsReceived { get; set; } = false; // Đã nhận tiền chưa?

        // Liên kết sự kiện
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }
    }
}