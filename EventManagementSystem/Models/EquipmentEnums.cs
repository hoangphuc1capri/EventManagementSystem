namespace EventManagementSystem.Models
{
    public enum EquipmentCategory
    {
        Audio,          // Âm thanh (Mic, Loa)
        Visual,         // Hình ảnh (Màn LED, Projector)
        Lighting,       // Ánh sáng
        Furniture,      // Bàn ghế
        IT,             // Laptop, Clicker
        Decor,          // Trang trí
        Other
    }

    public enum MaintenanceStatus
    {
        Reported,       // Mới báo hỏng
        InRepair,       // Đang sửa
        Fixed,          // Đã sửa xong -> Quay về kho
        Discarded       // Hỏng hẳn -> Vứt
    }
}