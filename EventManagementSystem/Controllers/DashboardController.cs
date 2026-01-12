using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,EventManager,Staff")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. Số liệu tổng (Cũ)
            var totalEvents = await _context.Events.CountAsync();
            var totalUsers = await _context.Users.CountAsync();
            var totalRegs = await _context.Registrations.CountAsync();
            var checkInCount = await _context.Registrations.CountAsync(r => r.Status == "CheckedIn");

            // 2. Tính toán phân bổ Loại sự kiện (Pie Chart)
            var eventTypes = await _context.Events
                .GroupBy(e => e.Type)
                .Select(g => new { Type = g.Key, Count = g.Count() })
                .ToListAsync();

            var typeLabels = eventTypes.Select(e => e.Type.ToString()).ToList();
            var typeData = eventTypes.Select(e => e.Count).ToList();

            // 3. Tính xu hướng đăng ký 7 ngày gần nhất (Line Chart)
            var sevenDaysAgo = DateTime.Now.AddDays(-6).Date;
            var trendQuery = await _context.Registrations
                .Where(r => r.RegisterDate >= sevenDaysAgo)
                .GroupBy(r => r.RegisterDate.Date)
                .Select(g => new { Date = g.Key, Count = g.Count() })
                .ToListAsync();

            var trendLabels = new List<string>();
            var trendData = new List<int>();

            for (int i = 0; i < 7; i++)
            {
                var date = sevenDaysAgo.AddDays(i);
                trendLabels.Add(date.ToString("dd/MM"));
                var data = trendQuery.FirstOrDefault(x => x.Date == date);
                trendData.Add(data?.Count ?? 0);
            }

            // 4. Lấy 5 sự kiện sắp tới
            var upcoming = await _context.Events
                .Where(e => e.StartDate >= DateTime.Now)
                .OrderBy(e => e.StartDate)
                .Take(5)
                .ToListAsync();

            var model = new DashboardViewModel
            {
                TotalEvents = totalEvents,
                TotalUsers = totalUsers,
                TotalRegistrations = totalRegs,
                CheckInCount = checkInCount,
                NoShowCount = totalRegs - checkInCount,

                EventTypeLabels = typeLabels,
                EventTypeData = typeData,

                TrendLabels = trendLabels,
                TrendData = trendData,

                UpcomingEvents = upcoming
            };

            return View(model);
        }
    }
}