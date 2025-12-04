using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Budget
    {
        public int Id { get; set; }

        [Required]
        public string ItemName { get; set; } = string.Empty; // Hạng mục chi: Thuê địa điểm, In ấn...

        [Column(TypeName = "decimal(18, 2)")]
        public decimal EstimatedCost { get; set; } // Chi phí dự kiến

        [Column(TypeName = "decimal(18, 2)")]
        public decimal ActualCost { get; set; } // Chi phí thực tế

        public string? InvoiceUrl { get; set; } // Link hóa đơn

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }
        public string Category { get; set; } = "Other"; // Logistics, Marketing, F&B, Staff, Equipment, Other
        public bool IsPaid { get; set; } = false; // False: Pending, True: Paid
    }
}