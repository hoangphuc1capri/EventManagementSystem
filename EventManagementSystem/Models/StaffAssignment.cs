using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class StaffAssignment
    {
        public int Id { get; set; }

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public string StaffId { get; set; } = string.Empty;
        [ForeignKey("StaffId")]

        public AppUser? Staff { get; set; }

        public DateTime AssignedDate { get; set; } = DateTime.Now;
        public string Role { get; set; } = "General"; // Ví dụ: Logistics, Media, Security, Reception

    }
}