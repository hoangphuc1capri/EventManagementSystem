using EventManagementSystem.Models;

namespace EventManagementSystem.Helpers
{
    public static class EventTemplateConfig
    {
        // Định nghĩa danh sách các Tab
        public static class Tabs
        {
            public const string Overview = "Overview";
            public const string Tasks = "Tasks";
            public const string Budget = "Budget";
            public const string Attendees = "Attendees";
            public const string Feedback = "Feedback";

            // Các Tab mở rộng (Sẽ làm ở các giai đoạn sau)
            public const string Schedule = "Schedule";       // Cho Workshop
            public const string Booths = "Booths";           // Cho Exhibition
            public const string Teams = "Teams";             // Cho Sport/TeamBuilding
            public const string Matches = "Matches";         // Cho Sport
            public const string Logistics = "Logistics";     // Cho Industrial Visit
        }

        // Cấu hình: Loại sự kiện nào -> Có những Tab nào?
        public static List<string> GetTabsForEvent(EventType type)
        {
            var commonTabs = new List<string> { Tabs.Overview, Tabs.Tasks, Tabs.Budget };

            switch (type)
            {
                case EventType.Workshop:
                    // Workshop cần quản lý người tham dự và feedback
                    commonTabs.AddRange(new[] { Tabs.Attendees, Tabs.Schedule, Tabs.Feedback });
                    break;

                case EventType.Exhibition:
                    // Triển lãm cần quản lý gian hàng, không quan trọng feedback cá nhân lắm
                    commonTabs.AddRange(new[] { Tabs.Booths, Tabs.Attendees });
                    break;

                case EventType.Sport:
                    // Thể thao cần Đội và Lịch đấu
                    commonTabs.AddRange(new[] { Tabs.Teams, Tabs.Matches });
                    break;

                case EventType.TeamBuilding:
                    commonTabs.AddRange(new[] { Tabs.Teams, Tabs.Feedback });
                    break;

                case EventType.IndustrialVisit:
                    commonTabs.AddRange(new[] { Tabs.Logistics, Tabs.Attendees });
                    break;

                default:
                    commonTabs.AddRange(new[] { Tabs.Attendees, Tabs.Feedback });
                    break;
            }

            return commonTabs;
        }

        // Hàm kiểm tra xem 1 sự kiện có Tab này không (Dùng trên View)
        public static bool HasTab(EventType type, string tabName)
        {
            return GetTabsForEvent(type).Contains(tabName);
        }

        // Lấy tên hiển thị cho Loại sự kiện (Dùng cho Badge)
        public static string GetTypeName(EventType type)
        {
            return type switch
            {
                EventType.Workshop => "Workshop / Seminar",
                EventType.Exhibition => "Exhibition",
                EventType.Sport => "Sports Event",
                EventType.TeamBuilding => "Team Building",
                EventType.IndustrialVisit => "Industrial Visit",
                _ => "General Event"
            };
        }

        // Lấy màu sắc cho Badge
        public static string GetTypeColor(EventType type)
        {
            return type switch
            {
                EventType.Workshop => "primary",
                EventType.Exhibition => "info",
                EventType.Sport => "danger",
                EventType.TeamBuilding => "warning",
                EventType.IndustrialVisit => "success",
                _ => "secondary"
            };
        }
    }
}