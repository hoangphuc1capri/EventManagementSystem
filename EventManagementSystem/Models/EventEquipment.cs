using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class EventEquipment
    {
        public int Id { get; set; }

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; } // <--- Thêm dấu chấm hỏi ?

        public int EquipmentId { get; set; }
        [ForeignKey("EquipmentId")]
        public Equipment? Equipment { get; set; } // <--- Thêm dấu chấm hỏi ?

        public int QuantityUsed { get; set; }
    }
}