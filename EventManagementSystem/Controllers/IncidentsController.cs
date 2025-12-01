using EventManagementSystem.Data;
using EventManagementSystem.Hubs;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Staff,EventManager,Admin")] // Admin có thể xem báo cáo sự cố
    public class IncidentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<EventHub> _hubContext;

        public IncidentsController(ApplicationDbContext context, IHubContext<EventHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // GET: Danh sách sự cố (Admin xem hết, Staff xem cái mình báo)
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var query = _context.Incidents
                .Include(i => i.Event)
                .Include(i => i.ReportedByUser)
                .AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                // Staff chỉ xem cái mình báo
                query = query.Where(i => i.ReportedByUserId == userId);
            }

            return View(await query.OrderByDescending(i => i.ReportedTime).ToListAsync());
        }

        // GET: Tạo báo cáo (Dành cho Staff)
        public IActionResult Create()
        {
            // Chỉ hiện các sự kiện đang diễn ra hoặc sắp tới
            ViewData["EventId"] = new SelectList(_context.Events.Where(e => e.IsActive), "Id", "Name");
            return View();
        }

        // POST: Lưu báo cáo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Incident incident)
        {
            incident.ReportedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            incident.ReportedTime = DateTime.Now;
            incident.IsResolved = false;

            if (ModelState.IsValid)
            {
                _context.Add(incident);
                await _context.SaveChangesAsync();
                await _hubContext.Clients.All.SendAsync("NewIncidentReported", incident);
                TempData["Success"] = "Đã báo cáo sự cố thành công!";
                return RedirectToAction(nameof(Index));
            }
            ViewData["EventId"] = new SelectList(_context.Events, "Id", "Name", incident.EventId);
            return View(incident);
        }

        // POST: Admin giải quyết sự cố
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Resolve(int id, string resolutionNotes)
        {
            var incident = await _context.Incidents.FindAsync(id);
            if (incident == null) return NotFound();

            incident.IsResolved = true;
            incident.ResolutionNotes = resolutionNotes;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã cập nhật trạng thái giải quyết.";
            return RedirectToAction(nameof(Index));
        }
    }
}