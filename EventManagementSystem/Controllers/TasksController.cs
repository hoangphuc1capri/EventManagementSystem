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
    [Authorize(Roles = "Admin,EventManager,Staff")] // Admin, EventManager và Staff được vào
    public class TasksController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<EventHub> _hubContext;
        private readonly NotificationService _notificationService;

        public TasksController(ApplicationDbContext context, IHubContext<EventHub> hubContext, NotificationService notificationService)
        {
            _context = context;
            _hubContext = hubContext;
            _notificationService = notificationService;
        }

        // GET: Create Task
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> Create(int eventId)
        {
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null) return NotFound();

            // Lấy danh sách Staff đã được phân công vào sự kiện này
            var staffIds = await _context.StaffAssignments
                .Where(sa => sa.EventId == eventId)
                .Select(sa => sa.StaffId)
                .ToListAsync();

            var staffs = await _context.Users.Where(u => staffIds.Contains(u.Id)).ToListAsync();

            var model = new TaskCreateViewModel
            {
                EventId = eventId,
                EventName = @event.Name,
                AvailableStaffs = staffs.Select(s => new SelectListItem
                {
                    Value = s.Id,
                    Text = $"{s.FullName} ({s.Email})"
                }).ToList()
            };

            return View(model);
        }

        // POST: Create Task
        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TaskCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                var @event = await _context.Events.FindAsync(model.EventId);
                var eventName = @event?.Name ?? "Event";

                // 1. Tạo Task
                var task = new TaskItem
                {
                    EventId = model.EventId,
                    Title = model.Title,
                    Description = model.Description,
                    Deadline = model.Deadline,
                    Phase = model.Phase,
                    Status = "Pending"
                };
                _context.Tasks.Add(task);
                await _context.SaveChangesAsync(); // Lưu để lấy TaskId

                // 2. Lưu danh sách người được giao vào bảng trung gian và gửi thông báo
                if (model.SelectedStaffIds != null)
                {
                    foreach (var staffId in model.SelectedStaffIds)
                    {
                        _context.TaskAssignments.Add(new TaskAssignment
                        {
                            TaskId = task.Id,
                            StaffId = staffId
                        });

                        // Gửi thông báo cho staff được giao việc
                        await _notificationService.NotifyUser(
                            staffId,
                            "New task assigned",
                            $"You have been assigned the task '{model.Title}' for the event '{eventName}'. Deadline: {model.Deadline:dd/MM/yyyy HH:mm}",
                            $"/Tasks/MyTasks"
                        );
                    }
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = "Task assigned successfully!";
                return RedirectToAction("Details", "Events", new { id = model.EventId });
            }

            // Load lại nếu lỗi
            // (Copy lại đoạn lấy Staff ở hàm GET Create paste vào đây)
            return View(model);
        }

        // GET: MyTasks (Sửa lại logic tìm kiếm)
        public async Task<IActionResult> MyTasks()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Tìm các Task mà userId nằm trong bảng phân công TaskAssignments
            var tasks = await _context.Tasks
                .Include(t => t.Event)
                .Include(t => t.TaskAssignments).ThenInclude(ta => ta.Staff) // Include để hiển thị tên đồng đội
                .Where(t => t.TaskAssignments.Any(ta => ta.StaffId == userId))
                .OrderBy(t => t.Deadline)
                .ToListAsync();

            return View(tasks);
        }

        // POST: Staff/Manager cập nhật trạng thái
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, string newStatus, string? returnUrl)
        {
            // Include TaskAssignments và Event để kiểm tra xem user có được giao việc này không
            var task = await _context.Tasks
                .Include(t => t.TaskAssignments)
                .Include(t => t.Event)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var currentUser = await _context.Users.FindAsync(currentUserId);
            var userName = currentUser?.FullName ?? "User";

            // Logic mới: Kiểm tra xem User có nằm trong danh sách được phân công không
            bool isAssigned = task.TaskAssignments.Any(ta => ta.StaffId == currentUserId);

            if (!isAssigned && !User.IsInRole("EventManager") && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            var oldStatus = task.Status;
            task.Status = newStatus;
            await _context.SaveChangesAsync();
            await _hubContext.Clients.All.SendAsync("UpdateTaskProgress", task.EventId);

            // Gửi thông báo cho EventManager khi staff cập nhật status
            if (task.Event?.CreatorId != null && task.Event.CreatorId != currentUserId)
            {
                await _notificationService.NotifyUser(
                    task.Event.CreatorId,
                    "Task has been updated",
                    $"Task '{task.Title}' has been updated by {userName} from '{oldStatus}' to '{newStatus}'",
                    $"/Events/Details/{task.EventId}"
                );
            }

            TempData["Success"] = $"Task status updated.";

            // Quay lại trang trước đó
            if (!string.IsNullOrEmpty(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction("MyTasks");
        }
        // GET: Hiện form để Staff viết báo cáo khi hoàn thành
        [Authorize(Roles = "Admin,EventManager,Staff")]
        public async Task<IActionResult> Complete(int id)
        {
            var task = await _context.Tasks.FindAsync(id);
            if (task == null) return NotFound();
            return View(task);
        }

        // POST: Lưu báo cáo và đánh dấu hoàn thành
        [HttpPost]
        [Authorize(Roles = "Admin,EventManager,Staff")]
        public async Task<IActionResult> Complete(int id, string reportContent)
        {
            var task = await _context.Tasks
                .Include(t => t.Event)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (task == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var currentUser = await _context.Users.FindAsync(currentUserId);
            var userName = currentUser?.FullName ?? "User";

            task.Status = "Done";
            task.ReportContent = reportContent;
            task.CompletedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            // Gửi thông báo cho EventManager khi task hoàn thành
            if (task.Event?.CreatorId != null && task.Event.CreatorId != currentUserId)
            {
                await _notificationService.NotifyUser(
                    task.Event.CreatorId,
                    "Task completed",
                    $"Task '{task.Title}' has been completed by {userName}. Please review the report and provide feedback.",
                    $"/Events/Details/{task.EventId}"
                );
            }

            TempData["Success"] = "Task completion reported!";
            return RedirectToAction("MyTasks");
        }
        // POST: Event Manager/Admin đánh giá Task
        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> RateTask(int taskId, int rating, string comment)
        {
            var task = await _context.Tasks
                .Include(t => t.Event)
                .Include(t => t.TaskAssignments)
                .FirstOrDefaultAsync(t => t.Id == taskId);
            if (task == null) return NotFound();

            task.PerformanceRating = rating;
            task.ManagerComment = comment;
            await _context.SaveChangesAsync();

            // Gửi thông báo cho tất cả staff được giao task này
            if (task.TaskAssignments != null)
            {
                foreach (var assignment in task.TaskAssignments)
                {
                    await _notificationService.NotifyUser(
                        assignment.StaffId,
                        "Task has been rated",
                        $"Task '{task.Title}' has been rated {rating}/5 stars. {(!string.IsNullOrEmpty(comment) ? $"Comment: {comment}" : "")}",
                        $"/Tasks/MyTasks"
                    );
                }
            }

            TempData["Success"] = "Task rating saved.";
            return RedirectToAction("Details", "Events", new { id = task.EventId });
        }

    }
}