using System.ComponentModel.DataAnnotations.Schema;
namespace EventManagementSystem.Models
{
    public class ExpenseAward
    {
        public int Id { get; set; }
        public string AwardName { get; set; } = string.Empty; // VD: Giải Nhất, Cúp Vô Địch
        public int Quantity { get; set; } = 1;

        [Column(TypeName = "decimal(18, 2)")]
        public decimal UnitPrice { get; set; } // Giá trị tiền thưởng/món

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public decimal Total => Quantity * UnitPrice;
    }
}