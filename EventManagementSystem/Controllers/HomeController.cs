using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace EventManagementSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context; // 1. Khai báo DbContext

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context; // 2. Inject DbContext
        }

        public async Task<IActionResult> Index()
        {
            // 3. Lấy danh sách sự kiện đang hoạt động (IsActive = true) và ngày chưa qua
            var events = await _context.Events
                .Include(e => e.Room) // Lấy kèm thông tin phòng
                .Where(e => e.IsActive && e.StartDate > DateTime.Now)
                .OrderBy(e => e.StartDate)
                .ToListAsync();

            return View(events);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult Calendar()
        {
            return View();
        }

        // GET: Lấy danh sách sự kiện trả về JSON cho Calendar
        public async Task<IActionResult> GetCalendarEvents()
        {
            var events = await _context.Events
                .Where(e => e.IsActive) // Chỉ lấy sự kiện đang hoạt động
                .Select(e => new
                {
                    id = e.Id,
                    title = e.Name,
                    start = e.StartDate.ToString("yyyy-MM-ddTHH:mm:ss"), // Định dạng ISO 8601
                    end = e.EndDate.ToString("yyyy-MM-ddTHH:mm:ss"),
                    url = "/Events/Details/" + e.Id, // Bấm vào sự kiện thì chuyển sang trang chi tiết
                    backgroundColor = e.StartDate < DateTime.Now ? "#6c757d" : "#3788d8", // Xám nếu đã qua, Xanh nếu sắp tới
                    borderColor = e.StartDate < DateTime.Now ? "#6c757d" : "#3788d8"
                })
                .ToListAsync();

            return Json(events);
        }
        public class EventDateUpdateModel
        {
            public int Id { get; set; }
            public DateTime Start { get; set; }
            public DateTime End { get; set; }
        }

        // POST: Cập nhật ngày khi kéo thả
        [HttpPost]
        [Authorize(Roles = "Admin")] // Chỉ Admin được kéo
        public async Task<IActionResult> UpdateEventDate([FromBody] EventDateUpdateModel data)
        {
            var evt = await _context.Events.FindAsync(data.Id);
            if (evt == null) return Json(new { success = false });

            evt.StartDate = data.Start;
            evt.EndDate = data.End;

            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
    }
}