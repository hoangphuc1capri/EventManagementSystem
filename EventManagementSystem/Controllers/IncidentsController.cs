using EventManagementSystem.Data;
using EventManagementSystem.Hubs;
using EventManagementSystem.Models;
using EventManagementSystem.Services;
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
        private readonly NotificationService _notificationService;

        public IncidentsController(ApplicationDbContext context, IHubContext<EventHub> hubContext, NotificationService notificationService)
        {
            _context = context;
            _hubContext = hubContext;
            _notificationService = notificationService;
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

                // Lấy thông tin event và người báo cáo
                var @event = await _context.Events
                    .Include(e => e.Creator)
                    .FirstOrDefaultAsync(e => e.Id == incident.EventId);
                var reporter = await _context.Users.FindAsync(incident.ReportedByUserId);
                var reporterName = reporter?.FullName ?? "Nhân viên";

                // Gửi thông báo cho EventManager
                if (@event?.CreatorId != null)
                {
                    await _notificationService.NotifyUser(
                        @event.CreatorId,
                        "Có sự cố mới được báo cáo",
                        $"{reporterName} đã báo cáo sự cố '{incident.Title}' tại sự kiện '{@event.Name}'. Mức độ: {incident.Severity}",
                        $"/Incidents"
                    );
                }

                TempData["Success"] = "Incident reported successfully!";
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
            var incident = await _context.Incidents
                .Include(i => i.Event)
                .FirstOrDefaultAsync(i => i.Id == id);
            if (incident == null) return NotFound();

            incident.IsResolved = true;
            incident.ResolutionNotes = resolutionNotes;
            await _context.SaveChangesAsync();

            // Gửi thông báo cho người báo cáo
            if (!string.IsNullOrEmpty(incident.ReportedByUserId))
            {
                await _notificationService.NotifyUser(
                    incident.ReportedByUserId,
                    "Incident resolved",
                    $"The incident '{incident.Title}' that you reported has been resolved. {(!string.IsNullOrEmpty(resolutionNotes) ? $"Notes: {resolutionNotes}" : "")}",
                    $"/Incidents"
                );
            }

            TempData["Success"] = "Resolution status updated.";
            return RedirectToAction(nameof(Index));
        }
    }
}