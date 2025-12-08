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

        public string? Brand { get; set; } // Hãng sản xuất (VD: Sony, JBL)
        public string? SerialNumber { get; set; } // Mã quản lý tài sản

        public EquipmentCategory Category { get; set; } = EquipmentCategory.Other;

        // --- QUẢN LÝ SỐ LƯỢNG (INVENTORY) ---
        public int TotalQuantity { get; set; } = 0; // Tổng tài sản

        public int BrokenQuantity { get; set; } = 0; // Số lượng đang hỏng

        public int MaintenanceQuantity { get; set; } = 0; // Số lượng đang đi bảo trì

        // Số lượng khả dụng = Tổng - (Đang hỏng + Đang sửa + Đang được sự kiện mượn)
        // Lưu ý: "Đang mượn" được tính toán từ bảng EventEquipments
        [NotMapped]
        public int AvailableQuantity => TotalQuantity - BrokenQuantity - MaintenanceQuantity;

        public string? Description { get; set; }

        public DateTime LastUpdated { get; set; } = DateTime.Now;

        // Quan hệ
        public ICollection<MaintenanceLog> MaintenanceLogs { get; set; } = new List<MaintenanceLog>();
        public ICollection<EventEquipment> EventEquipments { get; set; } = new List<EventEquipment>();
    }
}