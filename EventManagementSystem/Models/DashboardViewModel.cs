namespace EventManagementSystem.Models
{
    public class DashboardViewModel
    {
        // 1. Số liệu tổng (Cũ)
        public int TotalEvents { get; set; }
        public int TotalUsers { get; set; }
        public int TotalRegistrations { get; set; }
        public int CheckInCount { get; set; }
        public int NoShowCount { get; set; }

        // 2. Dữ liệu Biểu đồ Tròn: Tỷ lệ loại sự kiện (MỚI)
        public List<string> EventTypeLabels { get; set; } = new List<string>();
        public List<int> EventTypeData { get; set; } = new List<int>();

        // 3. Dữ liệu Biểu đồ Đường: Xu hướng đăng ký 7 ngày qua (MỚI)
        public List<string> TrendLabels { get; set; } = new List<string>();
        public List<int> TrendData { get; set; } = new List<int>();

        // 4. Danh sách sự kiện sắp tới (MỚI)
        public List<Event> UpcomingEvents { get; set; } = new List<Event>();
    }
}