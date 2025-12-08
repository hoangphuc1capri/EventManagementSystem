namespace EventManagementSystem.Models
{
    public class EventEquipmentViewModel
    {
        public int EventId { get; set; }
        public string EventName { get; set; } = string.Empty;

        public List<EquipmentSelection> AvailableEquipments { get; set; } = new List<EquipmentSelection>();
    }

    public class EquipmentSelection
    {
        public int EquipmentId { get; set; }
        public string EquipmentName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }

        // Thông tin kho
        public int TotalStock { get; set; }
        public int Available { get; set; } // Số lượng khả dụng thực tế

        // Dữ liệu nhập liệu
        public bool IsSelected { get; set; }
        public int QuantityNeeded { get; set; }
    }
}