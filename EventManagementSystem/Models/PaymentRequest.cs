using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class PaymentRequest
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty; // VD: Trả tiền cọc loa đài

        public string? Description { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Amount { get; set; }

        public string Category { get; set; } = "General"; // Logistics, Speaker, etc.

        public string? InvoiceUrl { get; set; } // Ảnh hóa đơn

        // Workflow Status: Pending -> Approved -> Paid (hoặc Rejected)
        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Ai yêu cầu?
        public string RequesterId { get; set; } = string.Empty;
        [ForeignKey("RequesterId")]
        public AppUser? Requester { get; set; }

        // Thuộc sự kiện nào?
        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }
    }
}