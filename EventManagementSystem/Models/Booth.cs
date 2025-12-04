using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Booth
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty; // VD: A-01, B-02
        public string Category { get; set; } = "Standard"; // Standard, VIP, Island
        
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Price { get; set; } = 0;

        public string Status { get; set; } = "Available"; // Available, Booked

        // Liên kết Sự kiện
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        // Liên kết Doanh nghiệp (Có thể null nếu chưa ai thuê)
        public int? ExhibitorId { get; set; }
        [ForeignKey("ExhibitorId")]
        public Exhibitor? Exhibitor { get; set; }
    }
}