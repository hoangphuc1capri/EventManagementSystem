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
    [Authorize(Roles = "EventManager,Staff")] // Chỉ 2 role này được vào
    public class TasksController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<EventHub> _hubContext;

        public TasksController(ApplicationDbContext context, IHubContext<EventHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }


        // GET: Hiển thị các nhiệm vụ của Staff
        public async Task<IActionResult> MyTasks()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var tasks = await _context.Tasks
                .Include(t => t.Event)
                .Where(t => t.AssigneeId == userId)
                .OrderBy(t => t.Deadline)
                .ToListAsync();

            return View(tasks);
        }

        // GET: Form tạo Task mới (Dành cho EventManager)
        [Authorize(Roles = "EventManager")]
        public async Task<IActionResult> Create(int eventId)
        {
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null) return NotFound();

            ViewBag.EventName = @event.Name;

            // Lấy danh sách Staff đã được phân công cho sự kiện này
            var staffIds = await _context.StaffAssignments
                .Where(sa => sa.EventId == eventId)
                .Select(sa => sa.StaffId)
                .ToListAsync();

            var staffs = await _context.Users.Where(u => staffIds.Contains(u.Id)).ToListAsync();
            ViewData["AssigneeId"] = new SelectList(staffs, "Id", "FullName");

            return View(new TaskItem { EventId = eventId, Deadline = DateTime.Now.AddDays(1) });
        }

        // POST: Lưu Task
        [HttpPost]
        [Authorize(Roles = "EventManager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TaskItem taskItem)
        {
            if (ModelState.IsValid)
            {
                taskItem.Status = "Pending"; // Mặc định
                _context.Add(taskItem);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã giao việc '{taskItem.Title}' thành công!";
                return RedirectToAction("Details", "Events", new { id = taskItem.EventId });
            }

            // Load lại ViewData nếu lỗi
            var staffs = await _context.Users.Where(u => User.IsInRole("Staff")).ToListAsync();
            ViewData["AssigneeId"] = new SelectList(staffs, "Id", "FullName", taskItem.AssigneeId);
            return View(taskItem);
        }

        // POST: Staff/Manager cập nhật trạng thái
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, string newStatus, string? returnUrl)
        {
            var task = await _context.Tasks.FindAsync(id);
            if (task == null) return NotFound();

            // Logic kiểm tra quyền (ví dụ: chỉ người được giao mới được đổi status)
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (task.AssigneeId != currentUserId && !User.IsInRole("EventManager"))
            {
                return Forbid();
            }

            task.Status = newStatus;
            await _context.SaveChangesAsync();
            await _hubContext.Clients.All.SendAsync("UpdateTaskProgress", task.EventId);

            TempData["Success"] = $"Đã cập nhật trạng thái công việc.";

            // Quay lại trang trước đó
            if (!string.IsNullOrEmpty(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction("MyTasks");
        }
        // GET: Hiện form để Staff viết báo cáo khi hoàn thành
        [Authorize(Roles = "Staff,EventManager")]
        public async Task<IActionResult> Complete(int id)
        {
            var task = await _context.Tasks.FindAsync(id);
            if (task == null) return NotFound();
            return View(task);
        }

        // POST: Lưu báo cáo và đánh dấu hoàn thành
        [HttpPost]
        [Authorize(Roles = "Staff,EventManager")]
        public async Task<IActionResult> Complete(int id, string reportContent)
        {
            var task = await _context.Tasks.FindAsync(id);
            if (task == null) return NotFound();

            task.Status = "Done";
            task.ReportContent = reportContent;
            task.CompletedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã báo cáo hoàn thành công việc!";
            return RedirectToAction("MyTasks");
        }
        // POST: Event Manager đánh giá Task
        [HttpPost]
        [Authorize(Roles = "EventManager")]
        public async Task<IActionResult> RateTask(int taskId, int rating, string comment)
        {
            var task = await _context.Tasks.Include(t => t.Event).FirstOrDefaultAsync(t => t.Id == taskId);
            if (task == null) return NotFound();

            task.PerformanceRating = rating;
            task.ManagerComment = comment;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã lưu đánh giá cho công việc.";
            return RedirectToAction("Details", "Events", new { id = task.EventId });
        }

    }
}