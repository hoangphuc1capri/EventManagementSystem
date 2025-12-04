using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Vehicle
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty; // VD: Xe số 1 (45 chỗ)
        public string? DriverName { get; set; } // Tài xế
        public string? PlateNumber { get; set; } // Biển số
        public int Capacity { get; set; } // Số ghế

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public ICollection<Registration> Passengers { get; set; } = new List<Registration>();
    }
}