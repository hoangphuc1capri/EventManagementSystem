using System.ComponentModel.DataAnnotations.Schema;
namespace EventManagementSystem.Models
{
    public class ExpenseSetup
    {
        public int Id { get; set; }
        public string ItemName { get; set; } = string.Empty; // Dựng Booth, Thuê loa đài...

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Cost { get; set; }

        public string Status { get; set; } = "Pending"; // Pending, Paid

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }
    }
}