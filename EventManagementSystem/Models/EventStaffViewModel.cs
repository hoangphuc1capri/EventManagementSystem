namespace EventManagementSystem.Models
{
    public class EventStaffViewModel
    {
        public int EventId { get; set; }
        public string EventName { get; set; } = string.Empty;

        // Danh sách nhân viên để Admin tích chọn
        public List<StaffSelection> AvailableStaffs { get; set; } = new List<StaffSelection>();
    }

    public class StaffSelection
    {
        public string StaffId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsSelected { get; set; } // Được chọn hay không
        public string AssignedRole { get; set; } = string.Empty; // Để lưu Role được chọn

    }
}