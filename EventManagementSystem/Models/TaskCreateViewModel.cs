using Microsoft.AspNetCore.Mvc.Rendering;

namespace EventManagementSystem.Models
{
    public class TaskCreateViewModel
    {
        public int EventId { get; set; }
        public string EventName { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime Deadline { get; set; } = DateTime.Now.AddDays(1);
        public string Phase { get; set; } = "PreEvent";

        // Danh sách Staff để chọn (Checkbox)
        public List<SelectListItem> AvailableStaffs { get; set; } = new List<SelectListItem>();

        // Danh sách ID các Staff đã được tích chọn
        public List<string> SelectedStaffIds { get; set; } = new List<string>();
    }
}