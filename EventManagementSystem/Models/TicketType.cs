using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class TicketType
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty; // VD: VIP, Regular

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Price { get; set; } = 0;

        public int Quantity { get; set; } = 0; // Số lượng vé bán ra của loại này

        public int? SectionId { get; set; }
        [ForeignKey("SectionId")]
        public Section? Section { get; set; }

        // Đã bán bao nhiêu?
        public int SoldCount { get; set; } = 0;

        public string? Description { get; set; } // Quyền lợi (VD: Bao gồm nước uống)

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }
    }
}