using EventManagementSystem.Models;

namespace EventManagementSystem.Helpers
{
    public static class EventTemplateConfig
    {
        // 1. ĐỊNH NGHĨA TÊN CÁC TAB (CONSTANTS)
        public static class Tabs
        {
            // --- Tab Cơ bản (Mọi sự kiện đều có) ---
            public const string Overview = "Overview";     // Tổng quan (Mô tả, File, Trend)
            public const string Tasks = "Tasks";           // Quản lý công việc (Kanban)
            public const string Budget = "Budget";         // Tài chính (Thu/Chi)
            public const string Attendees = "Attendees";   // Người tham gia + Vé + Sơ đồ ghế
            public const string Feedback = "Feedback";     // Đánh giá sau sự kiện

            // --- Tab Đặc thù (Tùy loại) ---
            public const string Schedule = "Schedule";     // Workshop (Lịch trình) & Visit (Lộ trình)
            public const string Booths = "Booths";         // Exhibition (Gian hàng)
            public const string Teams = "Teams";           // Sport & TeamBuilding (Quản lý Đội)
            public const string Matches = "Matches";       // Sport (Lịch đấu)
            public const string Logistics = "Logistics";   // Industrial Visit (Xe đưa đón)
        }

        // 2. LOGIC CẤU HÌNH: Loại sự kiện nào -> Có những Tab nào?
        public static List<string> GetTabsForEvent(EventType type)
        {
            // Các tab mặc định luôn có
            var tabs = new List<string>
            {
                Tabs.Overview,
                Tabs.Tasks,
                Tabs.Budget,
                Tabs.Attendees, // Chứa cả phần quản lý vé/sơ đồ ghế
                Tabs.Feedback
            };

            switch (type)
            {
                case EventType.Workshop:
                    // Workshop cần Lịch trình chi tiết (Agenda)
                    tabs.Add(Tabs.Schedule);
                    break;

                case EventType.Exhibition:
                    // Triển lãm cần Sơ đồ gian hàng
                    tabs.Add(Tabs.Booths);
                    break;

                case EventType.Sport:
                    // Thể thao cần Đội và Lịch đấu
                    tabs.Add(Tabs.Teams);
                    tabs.Add(Tabs.Matches);
                    break;

                case EventType.TeamBuilding:
                    // Team Building cần chia Đội và Bảng điểm (Game Matrix)
                    // (Trong View Details, ta dùng check Tabs.Teams để hiện tab Team Building)
                    tabs.Add(Tabs.Teams);
                    break;

                case EventType.IndustrialVisit:
                    // Tham quan cần Hậu cần (Xe) và Lộ trình (Timeline)
                    tabs.Add(Tabs.Logistics);
                    tabs.Add(Tabs.Schedule);
                    break;
            }

            return tabs;
        }

        // 3. CÁC HÀM HELPER HỖ TRỢ VIEW

        // Kiểm tra xem sự kiện có Tab này không
        public static bool HasTab(EventType type, string tabName)
        {
            return GetTabsForEvent(type).Contains(tabName);
        }

        // Lấy tên hiển thị tiếng Anh chuẩn cho Badge
        public static string GetTypeName(EventType type)
        {
            return type switch
            {
                EventType.Workshop => "Workshop / Seminar",
                EventType.Exhibition => "Exhibition / Expo",
                EventType.Sport => "Sport Tournament",
                EventType.TeamBuilding => "Team Building",
                EventType.IndustrialVisit => "Industrial Visit",
                _ => "General Event"
            };
        }

        // Lấy màu sắc Badge (Bootstrap Colors)
        public static string GetTypeColor(EventType type)
        {
            return type switch
            {
                EventType.Workshop => "primary",   // Blue
                EventType.Exhibition => "info",    // Cyan
                EventType.Sport => "danger",       // Red
                EventType.TeamBuilding => "warning", // Yellow
                EventType.IndustrialVisit => "success", // Green
                _ => "secondary"
            };
        }

        // Lấy Icon đại diện cho loại sự kiện
        public static string GetTypeIcon(EventType type)
        {
            return type switch
            {
                EventType.Workshop => "bi-easel",
                EventType.Exhibition => "bi-shop",
                EventType.Sport => "bi-trophy",
                EventType.TeamBuilding => "bi-puzzle",
                EventType.IndustrialVisit => "bi-bus-front",
                _ => "bi-calendar-event"
            };
        }
    }
}