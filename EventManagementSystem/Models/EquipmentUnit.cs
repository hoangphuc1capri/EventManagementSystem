using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public enum UnitStatus
    {
        Available,      // Trong kho, dùng tốt
        InUse,          // Đang cho sự kiện mượn
        Broken,         // Hỏng
        Maintenance,    // Đang sửa
        Lost            // Mất
    }

    public class EquipmentUnit
    {
        public int Id { get; set; }

        [Required]
        public string UnitCode { get; set; } = string.Empty; // VD: MIC-001, MIC-002

        public UnitStatus Status { get; set; } = UnitStatus.Available;

        public string? SerialNumber { get; set; } // Số S/N của nhà sản xuất (nếu có)

        public string? Note { get; set; } // Ghi chú riêng cho cái này (VD: Trầy xước nhẹ)
        public int? CurrentEventId { get; set; }

        // Thuộc loại thiết bị nào?
        public int EquipmentId { get; set; }
        [ForeignKey("EquipmentId")]
        public Equipment? Equipment { get; set; }

    }
}