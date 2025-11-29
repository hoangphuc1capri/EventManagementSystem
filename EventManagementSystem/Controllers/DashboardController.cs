using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")] // Sửa dòng này
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. Thống kê số lượng cơ bản
            var totalEvents = await _context.Events.CountAsync();
            var totalUsers = await _context.Users.CountAsync();
            var totalRegs = await _context.Registrations.CountAsync();

            // 2. Tính tỷ lệ Check-in
            var checkInCount = await _context.Registrations.CountAsync(r => r.Status == "CheckedIn");
            var noShowCount = totalRegs - checkInCount;

            // 3. Thống kê số sự kiện theo tháng (trong năm nay)
            var currentYear = DateTime.Now.Year;
            var eventsByMonth = await _context.Events
                .Where(e => e.StartDate.Year == currentYear)
                .GroupBy(e => e.StartDate.Month)
                .Select(g => new { Month = g.Key, Count = g.Count() })
                .OrderBy(x => x.Month)
                .ToListAsync();

            // Chuẩn bị dữ liệu cho biểu đồ cột
            var labels = new List<string>();
            var values = new List<int>();

            for (int i = 1; i <= 12; i++)
            {
                labels.Add("Tháng " + i);
                // Tìm xem tháng i có dữ liệu không, nếu không thì = 0
                var record = eventsByMonth.FirstOrDefault(x => x.Month == i);
                values.Add(record != null ? record.Count : 0);
            }

            // 4. Đóng gói vào ViewModel
            var model = new DashboardViewModel
            {
                TotalEvents = totalEvents,
                TotalUsers = totalUsers,
                TotalRegistrations = totalRegs,
                CheckInCount = checkInCount,
                NoShowCount = noShowCount,
                Labels = labels,
                DataValues = values
            };

            return View(model);
        }
    }
}