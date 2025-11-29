namespace EventManagementSystem.Models
{
    public class DashboardViewModel
    {
        public int TotalEvents { get; set; }
        public int TotalUsers { get; set; }
        public int TotalRegistrations { get; set; }
        public int TotalRevenue { get; set; }

        public int CheckInCount { get; set; }
        public int NoShowCount { get; set; }

        // SỬA Ở ĐÂY: Khởi tạo list rỗng ngay lập tức
        public List<string> Labels { get; set; } = new List<string>();
        public List<int> DataValues { get; set; } = new List<int>();
    }
}