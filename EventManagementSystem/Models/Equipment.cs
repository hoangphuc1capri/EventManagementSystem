using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Equipment
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? Brand { get; set; }
        public string? SerialNumber { get; set; } // Mã lô hàng (nếu quản lý theo lô)
        public EquipmentCategory Category { get; set; } = EquipmentCategory.Other;
        public string? Description { get; set; }
        public DateTime LastUpdated { get; set; } = DateTime.Now;

        // --- QUAN HỆ ---
        // Danh sách các thiết bị con (Vật lý)
        public ICollection<EquipmentUnit> Units { get; set; } = new List<EquipmentUnit>();

        // Bảng trung gian (Sự kiện nào mượn số lượng bao nhiêu)
        public ICollection<EventEquipment> EventEquipments { get; set; } = new List<EventEquipment>();
        public ICollection<MaintenanceLog> MaintenanceLogs { get; set; } = new List<MaintenanceLog>();

        // --- TÍNH TOÁN TỰ ĐỘNG (KHÔNG LƯU DB) ---
        [NotMapped]
        public int TotalQuantity => Units?.Count ?? 0;

        [NotMapped]
        public int BrokenQuantity => Units?.Count(u => u.Status == UnitStatus.Broken) ?? 0;

        [NotMapped]
        public int MaintenanceQuantity => Units?.Count(u => u.Status == UnitStatus.Maintenance) ?? 0;

        [NotMapped]
        public int InUseQuantity => Units?.Count(u => u.Status == UnitStatus.InUse) ?? 0;

        // Số lượng thực sự có thể cho mượn
        [NotMapped]
        public int AvailableQuantity => Units?.Count(u => u.Status == UnitStatus.Available) ?? 0;
    }
}