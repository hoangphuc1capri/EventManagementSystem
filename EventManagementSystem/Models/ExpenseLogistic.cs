using System.ComponentModel.DataAnnotations.Schema;
namespace EventManagementSystem.Models
{
    public class ExpenseLogistic
    {
        public int Id { get; set; }
        public string ItemName { get; set; } = string.Empty; // Thuê xe 45 chỗ, Suất ăn trưa...

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Cost { get; set; }

        public string? Vendor { get; set; } // Nhà cung cấp (VD: Nhà xe Phương Trang)

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }
    }
}