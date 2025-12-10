using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class MaintenanceLog
    {
        public int Id { get; set; }

        public string Description { get; set; } = string.Empty;
        public DateTime ReportedDate { get; set; } = DateTime.Now;
        public DateTime? ResolvedDate { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Cost { get; set; } = 0; // Chi phí sửa chữa

        public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Reported;

        public int EquipmentId { get; set; }
        [ForeignKey("EquipmentId")]
        public Equipment? Equipment { get; set; }
    }
}