using EventManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "EventManager")]
    public class LiveDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        public LiveDashboardController(ApplicationDbContext context) { _context = context; }

        public async Task<IActionResult> Index(int eventId)
        {
            var @event = await _context.Events
                .Include(e => e.Registrations)
                .Include(e => e.Tasks)
                .Include(e => e.Incidents)
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (@event == null) return NotFound();

            return View(@event);
        }

        // API để lấy lại số liệu khi cần (ví dụ: khi SignalR báo có thay đổi)
        [HttpGet]
        public async Task<IActionResult> GetLiveStats(int eventId)
        {
            var checkInCount = await _context.Registrations.CountAsync(r => r.EventId == eventId && r.Status == "CheckedIn");
            var taskDoneCount = await _context.Tasks.CountAsync(t => t.EventId == eventId && t.Status == "Done");
            var totalTasks = await _context.Tasks.CountAsync(t => t.EventId == eventId);

            return Json(new
            {
                checkInCount,
                taskDoneCount,
                totalTasks,
                taskProgress = totalTasks > 0 ? (taskDoneCount * 100 / totalTasks) : 0
            });
        }
        [HttpGet]
        public async Task<IActionResult> GetRegistrationTrend(int eventId)
        {
            // BƯỚC 1: Truy vấn Database (Lấy dữ liệu thô, không format string ở đây)
            var rawData = await _context.Registrations
                .Where(r => r.EventId == eventId)
                .GroupBy(r => r.RegisterDate.Date) // Gom nhóm theo ngày
                .Select(g => new
                {
                    RecordDate = g.Key, // Giữ nguyên kiểu DateTime
                    Count = g.Count()
                })
                .OrderBy(x => x.RecordDate)
                .ToListAsync(); // Thực thi câu lệnh SQL tại đây

            // BƯỚC 2: Xử lý dữ liệu trên RAM (Format string ở đây thoải mái)
            var result = rawData.Select(x => new
            {
                date = x.RecordDate.ToString("dd/MM"), // Format ngày tháng cho đẹp
                count = x.Count
            });

            return Json(result);
        }
    }
}