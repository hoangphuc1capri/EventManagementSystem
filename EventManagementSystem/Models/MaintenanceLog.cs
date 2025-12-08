using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class MaintenanceLog
    {
        public int Id { get; set; }

        public string Description { get; set; } = string.Empty; // Lỗi gì?
        public DateTime ReportedDate { get; set; } = DateTime.Now;
        public DateTime? ResolvedDate { get; set; }

        public decimal Cost { get; set; } = 0; // Chi phí sửa chữa

        public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Reported;

        public int EquipmentId { get; set; }
        [ForeignKey("EquipmentId")]
        public Equipment? Equipment { get; set; }
    }
}