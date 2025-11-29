namespace EventManagementSystem.Models
{
    public class EventEquipmentViewModel
    {
        public int EventId { get; set; }
        public string EventName { get; set; } = string.Empty; // Sửa dòng này

        // Danh sách các thiết bị để chọn
        public List<EquipmentSelection> AvailableEquipments { get; set; } = new List<EquipmentSelection>();
    }

    public class EquipmentSelection
    {
        public int EquipmentId { get; set; }
        public string EquipmentName { get; set; } = string.Empty; // Sửa dòng này
        public int MaxStock { get; set; } // Tổng kho đang có
        public bool IsSelected { get; set; } // Có chọn hay không
        public int QuantityNeeded { get; set; } // Số lượng mượn
    }
}