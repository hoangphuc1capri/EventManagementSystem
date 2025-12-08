using System.ComponentModel.DataAnnotations.Schema;
namespace EventManagementSystem.Models
{
    public class ExpenseSpeaker
    {
        public int Id { get; set; }
        public string SpeakerName { get; set; } = string.Empty; // Hoặc liên kết bảng Speaker

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Salary { get; set; } // Thù lao

        [Column(TypeName = "decimal(18, 2)")]
        public decimal TravelCost { get; set; } // Chi phí đi lại

        [Column(TypeName = "decimal(18, 2)")]
        public decimal StayCost { get; set; } // Chi phí ăn ở (Hotel)

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public decimal Total => Salary + TravelCost + StayCost;
    }
}