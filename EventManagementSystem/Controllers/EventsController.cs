using ClosedXML.Excel; // Thêm thư viện
using EventManagementSystem.Data;
using EventManagementSystem.Hubs;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization; // Để dùng [Authorize]
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims; // Nhớ thêm thư viện này để lấy User ID
using System.Threading.Tasks;

namespace EventManagementSystem.Controllers
{
    public class EventsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Services.EmailService _emailService;
        private readonly IHubContext<EventHub> _hubContext; // Thêm dòng này
        private readonly IWebHostEnvironment _webHostEnvironment; // Inject để lấy đường dẫn wwwroot
        private readonly UserManager<AppUser> _userManager;

        public EventsController(
            ApplicationDbContext context,
            Services.EmailService emailService,
            IHubContext<EventHub> hubContext,
            IWebHostEnvironment webHostEnvironment,
            UserManager<AppUser> userManager // <-- Add this parameter
        )
        {
            _context = context;
            _emailService = emailService;
            _hubContext = hubContext;
            _webHostEnvironment = webHostEnvironment;
            _userManager = userManager; // <-- Assign here
        }

        // GET: Events
        public async Task<IActionResult> Index(string searchString)
        {
            // Query cơ bản
            var events = _context.Events
                .Include(e => e.Creator)
                .Include(e => e.Room)
                .Include(e => e.Feedbacks) // <-- BẮT BUỘC PHẢI CÓ DÒNG NÀY
                .AsQueryable(); // Chuyển sang Queryable để nối chuỗi điều kiện

            // Nếu có từ khóa tìm kiếm
            if (!string.IsNullOrEmpty(searchString))
            {
                // Kiểm tra Description != null trước khi tìm
                events = events.Where(s => s.Name.Contains(searchString) ||
                                         (s.Description != null && s.Description.Contains(searchString)));
            }

            // Sắp xếp sự kiện mới nhất lên đầu
            events = events.OrderByDescending(e => e.StartDate);

            // Lưu lại từ khóa để hiển thị lại trên View
            ViewData["CurrentFilter"] = searchString;

            return View(await events.ToListAsync());
        }
        // GET: Events/Discover
        [AllowAnonymous] // Ai cũng xem được
        public async Task<IActionResult> Discover(string searchString, EventType? type, string sortOrder)
        {
            ViewData["CurrentFilter"] = searchString;
            ViewData["CurrentType"] = type;
            ViewData["DateSortParm"] = sortOrder == "date_desc" ? "date_asc" : "date_desc";

            var events = _context.Events
                .Include(e => e.Room)
                .Include(e => e.Creator)
                .Where(e => e.IsActive) // Chỉ lấy sự kiện đang hoạt động
                .AsQueryable();

            // 1. Lọc theo từ khóa
            if (!string.IsNullOrEmpty(searchString))
            {
                events = events.Where(s => s.Name.Contains(searchString) || s.Description.Contains(searchString));
            }

            // 2. Lọc theo loại sự kiện (Workshop, Sport...)
            if (type.HasValue)
            {
                events = events.Where(e => e.Type == type.Value);
            }

            // 3. Sắp xếp
            switch (sortOrder)
            {
                case "date_asc":
                    events = events.OrderBy(e => e.StartDate);
                    break;
                default: // Mặc định sự kiện mới nhất hoặc sắp diễn ra lên đầu
                    events = events.OrderBy(e => e.StartDate >= DateTime.Now ? 0 : 1).ThenBy(e => e.StartDate);
                    break;
            }

            return View(await events.ToListAsync());
        }

        // GET: Events/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var @event = await _context.Events
                // 1. THÔNG TIN CƠ BẢN
                .Include(e => e.Room)
                .Include(e => e.Creator)
                .Include(e => e.EventFiles) // File đính kèm

                // 2. MODULE CÔNG VIỆC (TASK & STAFF)
                .Include(e => e.StaffAssignments).ThenInclude(sa => sa.Staff) // Staff phụ trách
                .Include(e => e.Tasks).ThenInclude(t => t.TaskAssignments).ThenInclude(ta => ta.Staff) // Task & Người làm

                // 3. MODULE NGÂN SÁCH & TÀI NGUYÊN
                .Include(e => e.Budgets)
                .Include(e => e.EventEquipments).ThenInclude(ee => ee.Equipment)

                // 4. NGƯỜI THAM GIA & FEEDBACK
                .Include(e => e.Registrations).ThenInclude(r => r.User)
                .Include(e => e.Feedbacks).ThenInclude(f => f.User)
                .Include(e => e.Incidents) // Sự cố

                // 5. MODULE HỘI THẢO (WORKSHOP)
                .Include(e => e.Sessions).ThenInclude(s => s.Speaker)

                // 6. MODULE TRIỂN LÃM (EXHIBITION)
                .Include(e => e.Booths).ThenInclude(b => b.Exhibitor)

                // 7. MODULE THỂ THAO (SPORT)
                .Include(e => e.Teams)
                .Include(e => e.Matches).ThenInclude(m => m.TeamA)
                .Include(e => e.Matches).ThenInclude(m => m.TeamB)

                // 8. MODULE HẬU CẦN (LOGISTICS)
                .Include(e => e.Vehicles).ThenInclude(v => v.Passengers).ThenInclude(p => p.User)

                .Include(e => e.Games).ThenInclude(g => g.Scores)

                // 9. NHÀ TÀI TRỢ
                .Include(e => e.Sponsors)

                // 10. CHI PHÍ
                .Include(e => e.ExpenseSpeakers)
                .Include(e => e.ExpenseAwards)
                .Include(e => e.ExpenseLogistics)
                .Include(e => e.ExpenseSetups)

                .Include(e => e.PaymentRequests).ThenInclude(pr => pr.Requester) // <--- THÊM DÒNG NÀY

                .Include(e => e.TicketTypes)

                // TỐI ƯU HIỆU SUẤT (Quan trọng khi Include nhiều bảng)
                .AsSplitQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (@event == null) return NotFound();

            // --- LOGIC XỬ LÝ RIÊNG CHO SPORT ---
            if (@event.Type == EventManagementSystem.Models.EventType.Sport)
            {
                // Tự động tính bảng xếp hạng từ kết quả trận đấu
                ViewBag.Standings = CalculateStandings(@event.Matches.ToList(), @event.Teams.ToList());
            }

            ViewBag.EventId = id;


            // --- PHÂN LUỒNG GIAO DIỆN ---
            // Nếu là Admin/Manager -> Vào Dashboard quản trị
            if (User.Identity != null && User.Identity.IsAuthenticated && (User.IsInRole("Admin") || User.IsInRole("EventManager")))
            {
                return View("Details", @event);
            }

            // Nếu là Khách/User/Staff thường -> Vào trang Public đẹp
            return View("PublicDetails", @event);
        }

        // --- HELPER: HÀM TÍNH BẢNG XẾP HẠNG (SPORT) ---
        private List<TeamStanding> CalculateStandings(List<Match> matches, List<Team> teams)
        {
            // Khởi tạo danh sách điểm
            var standings = teams.Select(t => new TeamStanding { Team = t }).ToList();

            foreach (var match in matches.Where(m => m.Status == "Finished")) // Chỉ tính trận đã xong
            {
                var home = standings.FirstOrDefault(s => s.Team.Id == match.TeamAId);
                var away = standings.FirstOrDefault(s => s.Team.Id == match.TeamBId);

                if (home != null && away != null)
                {
                    // Cộng số trận & bàn thắng/thua
                    home.Played++; home.GoalsFor += match.ScoreA; home.GoalsAgainst += match.ScoreB;
                    away.Played++; away.GoalsFor += match.ScoreB; away.GoalsAgainst += match.ScoreA;

                    // Tính điểm (Thắng 3, Hòa 1, Thua 0)
                    if (match.ScoreA > match.ScoreB) { home.Won++; away.Lost++; }
                    else if (match.ScoreA < match.ScoreB) { away.Won++; home.Lost++; }
                    else { home.Drawn++; away.Drawn++; }
                }
            }

            // Sắp xếp: Điểm -> Hiệu số -> Bàn thắng
            return standings
                .OrderByDescending(x => x.Points)
                .ThenByDescending(x => x.GoalDifference)
                .ThenByDescending(x => x.GoalsFor)
                .ToList();
        }

        // GET: Events/Create
        [Authorize(Roles = "Admin,EventManager")]

        public IActionResult Create()
        {
            ViewData["CreatorId"] = new SelectList(_context.Users, "Id", "Id");
            // Mẹo nhỏ: Đổi "Location" thành "Name" để dropdown hiển thị Tên phòng thay vì Địa điểm
            ViewData["RoomId"] = new SelectList(_context.Rooms, "Id", "Name");
            return View();
        }


        // POST: Events/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,EventManager")]

        public async Task<IActionResult> Create(Event @event) // <--- Xóa [Bind] đi cho gọn và nhận đủ hết
        {
            // 1. Kiểm tra logic ngày tháng
            if (@event.EndDate < @event.StartDate)
            {
                ModelState.AddModelError("EndDate", "Ngày kết thúc phải sau ngày bắt đầu.");
            }

            // 2. Gán giá trị mặc định nếu null
            if (string.IsNullOrEmpty(@event.CreatorId))
            {
                @event.CreatorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            }

            // 3. Kiểm tra Model hợp lệ
            if (ModelState.IsValid)
            {
                _context.Add(@event);
                await _context.SaveChangesAsync();

                // Lưu thành công -> Chuyển hướng về trang chi tiết
                return RedirectToAction("Details", new { id = @event.Id });
            }

            // 4. NẾU LỖI -> Load lại danh sách phòng để hiện lại Form (Đây là lý do trang bị load lại)
            ViewData["RoomId"] = new SelectList(_context.Rooms, "Id", "Name", @event.RoomId);

            // Trả về View kèm thông báo lỗi
            return View(@event);
        }

        // GET: Events/Edit/5
        [Authorize(Roles = "Admin,EventManager")]

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var @event = await _context.Events
                    .Include(e => e.EventFiles) // <-- BẮT BUỘC PHẢI CÓ DÒNG NÀY
                    .FirstOrDefaultAsync(e => e.Id == id);
            if (@event == null)
            {
                return NotFound();
            }
            ViewData["CreatorId"] = new SelectList(_context.Users, "Id", "Id", @event.CreatorId);
            ViewData["RoomId"] = new SelectList(_context.Rooms, "Id", "Name", @event.RoomId);
            return View(@event);
        }

        // POST: Events/Edit/5
        [Authorize(Roles = "Admin,EventManager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Event @event) // <--- Xóa [Bind] ở đây nữa
        {
            if (id != @event.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(@event);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EventExists(@event.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["CreatorId"] = new SelectList(_context.Users, "Id", "Id", @event.CreatorId);
            ViewData["RoomId"] = new SelectList(_context.Rooms, "Id", "Name", @event.RoomId);
            return View(@event);
        }
        // POST: Xóa file đính kèm
        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> DeleteFile(int fileId)
        {
            var file = await _context.EventFiles.FindAsync(fileId);
            if (file == null) return NotFound();

            var eventId = file.EventId;

            // 1. Xóa file vật lý trên server để tiết kiệm dung lượng
            string webRootPath = _webHostEnvironment.WebRootPath;
            var fullPath = Path.Combine(webRootPath, file.FilePath.TrimStart('/'));
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }

            // 2. Xóa record trong database
            _context.EventFiles.Remove(file);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã xóa file thành công!";
            return RedirectToAction("Edit", new { id = eventId });
        }
        // GET: Events/Delete/5
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // SỬA LỖI: Đổi @ thành e
            var @event = await _context.Events
                .Include(e => e.Creator)
                .Include(e => e.Room)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (@event == null)
            {
                return NotFound();
            }

            return View(@event);
        }

        // POST: Events/Delete/5
        [Authorize(Roles = "Admin,EventManager")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var @event = await _context.Events.FindAsync(id);
            if (@event != null)
            {
                _context.Events.Remove(@event);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Xác nhận đăng ký
        [Authorize] // Bắt buộc phải đăng nhập mới được bấm
        public async Task<IActionResult> Register(int? id)
        {
            if (id == null) return NotFound();

            var @event = await _context.Events.Include(e => e.Room).FirstOrDefaultAsync(m => m.Id == id);
            if (@event == null) return NotFound();

            return View(@event);
        }

        
        // POST: Xử lý Đăng ký (Đã nâng cấp cho TicketType)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmRegister(int eventId, int? ticketTypeId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // 1. Lấy thông tin Event và TicketType
            var @event = await _context.Events.Include(e => e.Room).FirstOrDefaultAsync(e => e.Id == eventId);
            var ticketType = await _context.TicketTypes.FirstOrDefaultAsync(t => t.Id == ticketTypeId);

            if (@event == null) return NotFound();

            // 2. Xác định giá vé
            decimal finalPrice = 0;
            if (ticketType != null)
            {
                finalPrice = ticketType.Price;
                // Kiểm tra xem loại vé này còn không
                if (ticketType.SoldCount >= ticketType.Quantity)
                {
                    TempData["Error"] = "Loại vé này đã bán hết!";
                    return RedirectToAction("Details", new { id = eventId });
                }
            }
            else
            {
                finalPrice = @event.TicketPrice; // Fallback nếu không chọn loại vé
            }

            // 3. Kiểm tra trùng
            var existing = await _context.Registrations.FirstOrDefaultAsync(r => r.EventId == eventId && r.UserId == userId);
            if (existing != null)
            {
                if (existing.Status == "PendingPayment")
                    return RedirectToAction("Index", "Checkout", new { registrationId = existing.Id });

                TempData["Error"] = "Bạn đã đăng ký rồi.";
                return RedirectToAction("Details", new { id = eventId });
            }

            // 4. Xác định trạng thái
            string status = "Confirmed";

            // Nếu có phí -> Chờ thanh toán
            if (finalPrice > 0)
            {
                status = "PendingPayment";
            }
            // Nếu miễn phí -> Đã xác nhận & Tăng số lượng đã bán LUÔN
            else
            {
                status = "Confirmed";
                if (ticketType != null)
                {
                    ticketType.SoldCount += 1; // <--- CẬP NHẬT SỐ LƯỢNG (QUAN TRỌNG)
                }
            }

            // 5. Tạo Registration
            var reg = new Registration
            {
                EventId = eventId,
                UserId = userId,
                TicketTypeId = ticketTypeId, // Lưu loại vé
                RegisterDate = DateTime.Now,
                Status = status,
                TicketCode = Guid.NewGuid().ToString().ToUpper()
            };

            _context.Add(reg);
            await _context.SaveChangesAsync();

            // 6. Điều hướng
            if (status == "PendingPayment")
            {
                return RedirectToAction("Index", "Checkout", new { registrationId = reg.Id });
            }
            else
            {
                TempData["Success"] = "Đăng ký vé miễn phí thành công!";
                return RedirectToAction("Details", new { id = eventId });
            }
        }
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> ApproveUser(int registrationId)
        {
            var reg = await _context.Registrations
                .Include(r => r.Event).ThenInclude(e => e!.Room)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == registrationId);

            if (reg == null) return NotFound();

            // Cập nhật trạng thái thành Confirmed
            reg.Status = "Confirmed";
            await _context.SaveChangesAsync();

            // === GỬI EMAIL VÉ TẠI ĐÂY ===
            if (!string.IsNullOrEmpty(reg.User?.Email) && reg.Event != null)
            {
                string subject = $"[Vé tham dự] Xác nhận tham gia: {reg.Event.Name}";
                string content = $@"
            <h3>Chúc mừng {reg.User.FullName},</h3>
            <p>Đăng ký của bạn đã được <strong>DUYỆT THÀNH CÔNG</strong>.</p>
            <p><strong>Sự kiện:</strong> {reg.Event.Name}</p>
            <p><strong>Thời gian:</strong> {reg.Event.StartDate:dd/MM/yyyy HH:mm}</p>
            <p><strong>Địa điểm:</strong> {reg.Event.Room?.Name} ({reg.Event.Room?.Location})</p>
            <hr/>
            <h2 style='color:green;'>MÃ VÉ: {reg.TicketCode}</h2>
            <p>Vui lòng mang mã QR trong mục 'Vé của tôi' đến để check-in.</p>";

                _ = _emailService.SendEmailAsync(reg.User.Email, subject, content);
            }

            TempData["Success"] = $"Đã duyệt vé cho {reg.User?.FullName} thành công!";
            return RedirectToAction("Details", new { id = reg.EventId });
        }

        [Authorize(Roles = "Admin,EventManager")] // Admin có thể xóa để dọn dẹp hệ thống
        public async Task<IActionResult> CancelUser(int registrationId)
        {
            var reg = await _context.Registrations.FindAsync(registrationId);
            if (reg == null) return NotFound();

            reg.Status = "Cancelled";
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã hủy vé của người tham gia.";
            return RedirectToAction("Details", new { id = reg.EventId });
        }

        // GET: Mở form phân bổ thiết bị
        [Authorize(Roles = "EventManager,Admin")]
        public async Task<IActionResult> AssignEquipment(int id)
        {
            var @event = await _context.Events.FindAsync(id);
            if (@event == null) return NotFound();

            // 1. Lấy tất cả loại thiết bị kèm theo danh sách Unit con
            var allEquipments = await _context.Equipments
                .Include(e => e.Units)
                .ToListAsync();

            // 2. Lấy thông tin phân bổ hiện tại (Số lượng đã đăng ký mượn)
            var currentAssignments = await _context.EventEquipments
                                                   .Where(x => x.EventId == id)
                                                   .ToListAsync();

            // 3. Map sang ViewModel
            var model = new EventEquipmentViewModel
            {
                EventId = @event.Id,
                EventName = @event.Name,
                AvailableEquipments = allEquipments.Select(eq => {
                    var assignedItem = currentAssignments.FirstOrDefault(x => x.EquipmentId == eq.Id);

                    // Tính số lượng đang giữ bởi sự kiện này (để hiển thị lại cho đúng)
                    // Logic: Số lượng khả dụng HIỆN TẠI + Số lượng MÌNH đang giữ
                    int myHolding = eq.Units.Count(u => u.CurrentEventId == id);
                    int realAvailable = eq.Units.Count(u => u.Status == UnitStatus.Available);

                    return new EquipmentSelection
                    {
                        EquipmentId = eq.Id,
                        EquipmentName = eq.Name,
                        ImageUrl = eq.ImageUrl,

                        // Hiển thị tổng tồn kho và số lượng có thể mượn (bao gồm cả cái mình đang giữ)
                        TotalStock = eq.TotalQuantity,
                        Available = realAvailable + myHolding,

                        IsSelected = assignedItem != null,
                        QuantityNeeded = assignedItem?.QuantityUsed ?? 0
                    };
                }).ToList()
            };

            return View(model);
        }

        // POST: Lưu phân bổ & Cập nhật trạng thái Unit
        [HttpPost]
        [Authorize(Roles = "EventManager,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignEquipment(EventEquipmentViewModel model)
        {
            // --- BƯỚC 1: RESET (HOÀN TRẢ THIẾT BỊ CŨ VỀ KHO) ---
            // Tìm tất cả Unit đang được giữ bởi sự kiện này -> Trả về Available
            var unitsInUse = await _context.EquipmentUnits
                .Where(u => u.CurrentEventId == model.EventId)
                .ToListAsync();

            foreach (var unit in unitsInUse)
            {
                unit.Status = UnitStatus.Available;
                unit.CurrentEventId = null;
            }

            // Xóa bản ghi trong bảng trung gian
            var oldRecords = _context.EventEquipments.Where(x => x.EventId == model.EventId);
            _context.EventEquipments.RemoveRange(oldRecords);

            await _context.SaveChangesAsync(); // Lưu tạm thời để giải phóng kho


            // --- BƯỚC 2: PHÂN BỔ MỚI (LẤY TỪ KHO RA) ---
            if (model.AvailableEquipments != null)
            {
                foreach (var item in model.AvailableEquipments)
                {
                    if (item.IsSelected && item.QuantityNeeded > 0)
                    {
                        // Tìm các Unit đang rảnh của loại thiết bị này
                        var availableUnits = await _context.EquipmentUnits
                            .Where(u => u.EquipmentId == item.EquipmentId && u.Status == UnitStatus.Available)
                            .OrderBy(u => u.UnitCode) // Lấy theo thứ tự mã
                            .Take(item.QuantityNeeded) // Chỉ lấy đủ số lượng cần
                            .ToListAsync();

                        // Kiểm tra nếu không đủ hàng
                        int quantityToAssign = availableUnits.Count;
                        if (quantityToAssign < item.QuantityNeeded)
                        {
                            TempData["Warning"] = $"Thiết bị {item.EquipmentName} không đủ số lượng. Chỉ gán được {quantityToAssign} cái.";
                        }

                        // Cập nhật trạng thái các Unit này thành InUse
                        foreach (var unit in availableUnits)
                        {
                            unit.Status = UnitStatus.InUse;
                            unit.CurrentEventId = model.EventId;
                        }

                        // Lưu vào bảng trung gian (Để hiển thị số lượng tổng quát)
                        if (quantityToAssign > 0)
                        {
                            _context.EventEquipments.Add(new EventEquipment
                            {
                                EventId = model.EventId,
                                EquipmentId = item.EquipmentId,
                                QuantityUsed = quantityToAssign
                            });
                        }
                    }
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Cập nhật thiết bị và kho thành công!";

            return RedirectToAction("Details", new { id = model.EventId });
        }

        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> ExportParticipants(int id)
        {
            // Lấy danh sách người tham gia
            var registrations = await _context.Registrations
                .Include(r => r.User)
                .Include(r => r.Event)
                .Where(r => r.EventId == id)
                .ToListAsync();

            if (!registrations.Any()) return NotFound("Không có dữ liệu để xuất.");

            var eventName = registrations.First().Event?.Name ?? "SuKien";

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("DanhSachThamGia");
                var currentRow = 1;

                // Tiêu đề
                worksheet.Cell(currentRow, 1).Value = "STT";
                worksheet.Cell(currentRow, 2).Value = "Họ Tên";
                worksheet.Cell(currentRow, 3).Value = "Email";
                worksheet.Cell(currentRow, 4).Value = "Mã Vé";
                worksheet.Cell(currentRow, 5).Value = "Ngày Đăng Ký";
                worksheet.Cell(currentRow, 6).Value = "Trạng Thái";

                // Định dạng Header đậm
                worksheet.Range("A1:F1").Style.Font.Bold = true;
                worksheet.Range("A1:F1").Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Dữ liệu
                foreach (var item in registrations)
                {
                    currentRow++;
                    worksheet.Cell(currentRow, 1).Value = currentRow - 1;
                    worksheet.Cell(currentRow, 2).Value = item.User?.FullName;
                    worksheet.Cell(currentRow, 3).Value = item.User?.Email;
                    worksheet.Cell(currentRow, 4).Value = item.TicketCode;
                    worksheet.Cell(currentRow, 5).Value = item.RegisterDate.ToString("dd/MM/yyyy HH:mm");

                    var statusCell = worksheet.Cell(currentRow, 6);
                    statusCell.Value = item.Status;

                    // Tô màu trạng thái
                    if (item.Status == "CheckedIn") statusCell.Style.Font.FontColor = XLColor.Green;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"DS_ThamGia_{eventName}.xlsx");
                }
            }
        }
        // GET: Mở form phân công
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> AssignStaff(int id)
        {
            var @event = await _context.Events.FindAsync(id);
            if (@event == null) return NotFound();

            // Lấy tất cả user là Staff
            // Lưu ý: Đảm bảo bạn đã Inject UserManager và RoleManager
            var staffUsers = await _userManager.GetUsersInRoleAsync("Staff");

            // Lấy danh sách phân công hiện tại (để lấy Role cũ)
            var currentAssignments = await _context.StaffAssignments
                .Where(sa => sa.EventId == id)
                .ToListAsync(); // Load hết về bộ nhớ để dễ xử lý

            var model = new EventStaffViewModel
            {
                EventId = @event.Id,
                EventName = @event.Name,
                AvailableStaffs = staffUsers.Select(s => {
                    // Tìm xem nhân viên này đã có trong danh sách phân công chưa
                    var existing = currentAssignments.FirstOrDefault(sa => sa.StaffId == s.Id);

                    return new StaffSelection
                    {
                        StaffId = s.Id,
                        FullName = s.FullName,
                        Email = s.Email ?? "",
                        IsSelected = existing != null, // Nếu tìm thấy tức là đã chọn
                        AssignedRole = existing?.Role ?? "General" // Lấy Role cũ, nếu chưa có thì mặc định General
                    };
                }).ToList()
            };

            return View(model);
        }

        // POST: Lưu phân công (Kèm Role)
        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignStaff(EventStaffViewModel model)
        {
            // 1. Xóa phân công cũ
            var oldRecords = _context.StaffAssignments.Where(x => x.EventId == model.EventId);
            _context.StaffAssignments.RemoveRange(oldRecords);

            // 2. Thêm phân công mới (KÈM ROLE)
            foreach (var item in model.AvailableStaffs)
            {
                if (item.IsSelected)
                {
                    _context.StaffAssignments.Add(new StaffAssignment
                    {
                        EventId = model.EventId,
                        StaffId = item.StaffId,
                        AssignedDate = DateTime.Now,
                        Role = item.AssignedRole // <-- Lưu Role được chọn từ dropdown
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật đội ngũ nhân sự và vị trí!";
            return RedirectToAction("Details", new { id = model.EventId });
        }

        // GET: Hiện form soạn email gửi cho tất cả người tham gia
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> SendAnnouncement(int id)
        {
            var @event = await _context.Events.FindAsync(id);
            if (@event == null) return NotFound();

            ViewData["EventName"] = @event.Name;
            ViewData["EventId"] = id;

            // Đếm số lượng người sẽ nhận được mail (Chỉ gửi cho người đã vé Confirmed)
            var recipientCount = await _context.Registrations.CountAsync(r => r.EventId == id && r.Status == "Confirmed");
            ViewData["RecipientCount"] = recipientCount;

            return View();
        }

        // POST: Thực hiện gửi email
        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendAnnouncement(int eventId, string subject, string message)
        {
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null) return NotFound();

            // 1. Lấy danh sách người tham gia đã được duyệt (Confirmed)
            var confirmedUsers = await _context.Registrations
                .Include(r => r.User)
                .Where(r => r.EventId == eventId && r.Status == "Confirmed")
                .Select(r => r.User!.Email)
                .ToListAsync();

            if (!confirmedUsers.Any())
            {
                TempData["Error"] = "Không có người tham gia nào (trạng thái Confirmed) để gửi mail.";
                return RedirectToAction("Details", new { id = eventId });
            }

            // 2. Gửi email vòng lặp (Trong thực tế nên dùng Background Job như Hangfire, nhưng đồ án dùng foreach là ổn)
            int count = 0;
            foreach (var email in confirmedUsers)
            {
                if (!string.IsNullOrEmpty(email))
                {
                    // Thêm tiêu đề sự kiện vào subject để rõ ràng
                    string finalSubject = $"[Thông báo: {@event.Name}] {subject}";
                    string finalBody = $@"
                <h3>Xin chào,</h3>
                <p>Ban tổ chức sự kiện <strong>{@event.Name}</strong> có thông báo mới:</p>
                <div style='background-color: #f8f9fa; padding: 15px; border-left: 5px solid #0d6efd;'>
                    {message.Replace("\n", "<br>")}
                </div>
                <hr/>
                <p>Vui lòng cập nhật thông tin và tham gia đúng giờ.</p>
                <p>Trân trọng,<br>Ban tổ chức EMS.</p>";

                    // Chạy bất đồng bộ không chờ (fire and forget) để web không bị đơ
                    _ = _emailService.SendEmailAsync(email, finalSubject, finalBody);
                    count++;
                }
            }

            TempData["Success"] = $"Đã gửi thông báo thành công cho {count} người tham gia!";
            return RedirectToAction("Details", new { id = eventId });
        }

        // POST: Sao chép sự kiện
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> Duplicate(int id)
        {
            // 1. Tìm sự kiện gốc
            var originalEvent = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            if (originalEvent == null) return NotFound();

            // 2. Tạo đối tượng mới dựa trên dữ liệu cũ
            var newEvent = new Event
            {
                Name = $"[Copy] {originalEvent.Name}", // Thêm chữ Copy để phân biệt
                Description = originalEvent.Description,
                ImageUrl = originalEvent.ImageUrl,
                RoomId = originalEvent.RoomId, // Giữ nguyên phòng

                // Đặt thời gian là ngày hiện tại (Admin phải sửa lại)
                StartDate = DateTime.Now.AddDays(1),
                EndDate = DateTime.Now.AddDays(1).AddHours(2),

                IsActive = false, // Để False (Nháp) để Admin sửa xong mới Publish
                CreatorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ""
            };

            // 3. Lưu vào DB
            _context.Events.Add(newEvent);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã sao chép sự kiện thành công! Vui lòng cập nhật thời gian.";

            // Chuyển hướng ngay đến trang Edit của sự kiện mới
            return RedirectToAction("Edit", new { id = newEvent.Id });
        }

        // POST: Gửi email nhắc nhở tự động
        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendReminder(int id)
        {
            var @event = await _context.Events.Include(e => e.Room).FirstOrDefaultAsync(e => e.Id == id);
            if (@event == null) return NotFound();

            // 1. Lấy danh sách người đã có vé (Confirmed)
            var participants = await _context.Registrations
                .Include(r => r.User)
                .Where(r => r.EventId == id && r.Status == "Confirmed")
                .Select(r => r.User!.Email) // Lấy Email
                .ToListAsync();

            if (!participants.Any())
            {
                TempData["Error"] = "Không có người tham gia nào để nhắc nhở.";
                return RedirectToAction("Details", new { id });
            }

            // 2. Nội dung Email nhắc nhở chuẩn
            string subject = $"[Nhắc hẹn] Sự kiện sắp diễn ra: {@event.Name}";
            string body = $@"
        <div style='font-family: Arial, sans-serif; padding: 20px; border: 1px solid #ddd;'>
            <h2 style='color: #0d6efd;'>⏰ Đừng quên cuộc hẹn của chúng ta!</h2>
            <p>Xin chào,</p>
            <p>Đây là email nhắc nhở từ Ban tổ chức. Sự kiện <strong>{@event.Name}</strong> sẽ diễn ra sắp tới.</p>
            <ul>
                <li><strong>Thời gian:</strong> {@event.StartDate:dd/MM/yyyy HH:mm}</li>
                <li><strong>Địa điểm:</strong> {@event.Room?.Name} - {@event.Room?.Location}</li>
            </ul>
            <p>Vui lòng chuẩn bị vé QR Code sẵn sàng để check-in.</p>
            <p>Hẹn gặp bạn tại sự kiện!</p>
        </div>";

            // 3. Gửi (Fire and forget)
            int count = 0;
            foreach (var email in participants)
            {
                if (!string.IsNullOrEmpty(email))
                {
                    _ = _emailService.SendEmailAsync(email, subject, body);
                    count++;
                }
            }

            TempData["Success"] = $"Đã gửi nhắc nhở cho {count} người tham gia.";
            return RedirectToAction("Details", new { id });
        }
        // GET: Hiển thị form thêm Task cho một sự kiện
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> AddTask(int eventId)
        {
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null) return NotFound();

            ViewBag.EventName = @event.Name;
            ViewBag.EventId = eventId;

            // Lấy danh sách Staff đã được phân công cho sự kiện này để giao việc
            var assignedStaffs = await _context.StaffAssignments
                .Where(sa => sa.EventId == eventId)
                .Select(sa => sa.Staff)
                .ToListAsync();

            ViewData["AssigneeId"] = new SelectList(assignedStaffs, "Id", "FullName");

            return View(new TaskItem { EventId = eventId });
        }

        // POST: Lưu Task mới
        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> AddTask(TaskItem taskItem)
        {
            if (ModelState.IsValid)
            {
                _context.Tasks.Add(taskItem);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã thêm công việc mới!";
                return RedirectToAction("Details", new { id = taskItem.EventId });
            }
            // (Load lại ViewData nếu lỗi)
            return View(taskItem);
        }

        // POST: Staff cập nhật trạng thái công việc
        [HttpPost]
        [Authorize(Roles = "Staff,EventManager")]
        public async Task<IActionResult> UpdateTaskStatus(int taskId, string status)
        {
            var task = await _context.Tasks.FindAsync(taskId);
            if (task == null) return NotFound();

            task.Status = status;
            await _context.SaveChangesAsync();

            return RedirectToAction("Details", new { id = task.EventId });
        }


        private bool EventExists(int id)
        {
            return _context.Events.Any(e => e.Id == id);
        }
        // POST: Xử lý Upload file (có thể gọi từ trang Edit)
        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> UploadFiles(int eventId, List<IFormFile> files)
        {
            var @event = await _context.Events.FindAsync(eventId);
            if (@event == null || files == null || files.Count == 0)
            {
                return RedirectToAction("Edit", new { id = eventId });
            }

            foreach (var file in files)
            {
                // Tạo đường dẫn lưu file an toàn
                string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                var eventFile = new EventFile
                {
                    EventId = eventId,
                    FileName = file.FileName,
                    FilePath = "/uploads/" + uniqueFileName, // Lưu đường dẫn web
                    FileSize = file.Length
                };
                _context.EventFiles.Add(eventFile);
            }
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã upload file thành công!";
            return RedirectToAction("Edit", new { id = eventId });
        }
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> Report(int id)
        {
            // Include TẤT CẢ mọi thứ
            var @event = await _context.Events
                .Include(e => e.Room)
                .Include(e => e.Registrations)
                .Include(e => e.Budgets)
                .Include(e => e.Feedbacks)
                .Include(e => e.Tasks)
                    .ThenInclude(t => t.TaskAssignments)
                        .ThenInclude(ta => ta.Staff)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (@event == null) return NotFound();
            return View(@event);
        }
        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> AutoGenerateTeams(int eventId, int numberOfTeams)
        {
            // --- KHÚC QUAN TRỌNG NHẤT: TẠO ĐỘI NGAY LẬP TỨC ---
            // Không kiểm tra có người hay chưa, cứ tạo khung đội trước

            var colors = new[] { "Red", "Blue", "Green", "Yellow", "Orange", "Purple", "Pink", "Black" };
            int countCreated = 0;

            for (int i = 0; i < numberOfTeams; i++)
            {
                var teamName = $"Team {colors[i % colors.Length]}";

                // Kiểm tra trùng tên trong sự kiện này
                bool exists = await _context.Teams.AnyAsync(t => t.EventId == eventId && t.Name == teamName);
                if (!exists)
                {
                    var team = new Team
                    {
                        Name = teamName,
                        EventId = eventId,
                        LogoUrl = $"https://ui-avatars.com/api/?name={teamName}&background=random&color=fff&size=128"
                    };
                    _context.Teams.Add(team);
                    countCreated++;
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã tạo thành công {countCreated} đội mới!";

            // --- QUAY VỀ TRANG GIAO DIỆN (KHÔNG TRẢ VỀ JSON) ---
            return RedirectToAction("Details", "Events", new { id = eventId });
        }
        // POST: Đăng ký làm Vận động viên (Join Team)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterAsAthlete(int eventId, int teamId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // 1. Check xem đã đăng ký chưa (Dù là khán giả hay VĐV cũng chỉ đc 1 vé)
            var existing = await _context.Registrations.AnyAsync(r => r.EventId == eventId && r.UserId == userId);
            if (existing)
            {
                TempData["Error"] = "Bạn đã đăng ký sự kiện này rồi. Vui lòng kiểm tra vé.";
                return RedirectToAction("Details", new { id = eventId });
            }

            // 2. Tạo vé Vận động viên
            var registration = new Registration
            {
                EventId = eventId,
                UserId = userId,
                TeamId = teamId, // <-- Quan trọng: Gán vào đội
                RegisterDate = DateTime.Now,
                Status = "Confirmed", // VĐV thường được duyệt luôn hoặc Pending tùy bạn
                TicketCode = Guid.NewGuid().ToString().ToUpper()
            };

            _context.Add(registration);
            await _context.SaveChangesAsync();

            var team = await _context.Teams.FindAsync(teamId);
            TempData["Success"] = $"Chúc mừng! Bạn đã trở thành VĐV của đội {team?.Name}.";

            return RedirectToAction("Details", new { id = eventId });
        }
        // GET: Xem Báo cáo Tài chính (Quyết toán)
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<IActionResult> FinancialReport(int id)
        {
            var @event = await _context.Events
                // Include Nguồn thu
                .Include(e => e.Sponsors)
                .Include(e => e.Registrations)
                // Include Chi phí chung
                .Include(e => e.Budgets)
                // Include Chi phí đặc thù (Phase 2)
                .Include(e => e.ExpenseSpeakers)
                .Include(e => e.ExpenseAwards)
                .Include(e => e.ExpenseLogistics)
                .Include(e => e.ExpenseSetups)
                // Include Yêu cầu thanh toán (Phase 3)
                .Include(e => e.PaymentRequests).ThenInclude(pr => pr.Requester)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (@event == null) return NotFound();

            return View(@event);
        }
        // GET: /Events/SeatSelection/5
        [Authorize] // Bắt buộc đăng nhập
        public async Task<IActionResult> SeatSelection(int id)
        {
            var @event = await _context.Events
                .Include(e => e.Room).ThenInclude(r => r.Sections).ThenInclude(s => s.Seats)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (@event == null || @event.Room?.Sections == null || !@event.Room.Sections.Any(s => s.Type == SectionType.Seated))
            {
                // Nếu sự kiện không có khu vực ghế ngồi -> quay về trang đăng ký thường
                return RedirectToAction("Details", new { id = id });
            }

            // Lấy danh sách ID các ghế đã được đặt cho sự kiện này
            var bookedSeatIds = await _context.Registrations
                .Where(r => r.EventId == id && r.SeatId != null && (r.Status == "Confirmed" || r.Status == "PendingPayment"))
                .Select(r => r.SeatId.Value)
                .ToListAsync();

            ViewBag.BookedSeats = bookedSeatIds;
            return View(@event);
        }
        // POST: /Events/ConfirmSeatBooking
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmSeatBooking(int eventId, int seatId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Kiểm tra xem ghế còn trống không (đề phòng 2 người cùng đặt 1 lúc)
            bool isSeatTaken = await _context.Registrations.AnyAsync(r => r.EventId == eventId && r.SeatId == seatId);
            if (isSeatTaken)
            {
                TempData["Error"] = "Sorry, this seat has just been taken. Please choose another one.";
                return RedirectToAction("SeatSelection", new { id = eventId });
            }

            // Lấy thông tin giá tiền từ ghế/khu vực
            var seat = await _context.Seats.Include(s => s.Section).FirstOrDefaultAsync(s => s.Id == seatId);
            if (seat == null) return NotFound();

            decimal price = seat.Section.BasePrice;

            // Tạo vé mới
            var registration = new Registration
            {
                EventId = eventId,
                UserId = userId,
                SeatId = seatId, // <-- GÁN GHẾ ĐÃ CHỌN
                RegisterDate = DateTime.Now,
                Status = (price > 0) ? "PendingPayment" : "Confirmed",
                TicketCode = Guid.NewGuid().ToString().ToUpper()
            };

            _context.Registrations.Add(registration);
            await _context.SaveChangesAsync();

            // Điều hướng
            if (price > 0)
            {
                return RedirectToAction("Index", "Checkout", new { registrationId = registration.Id });
            }
            else
            {
                TempData["Success"] = $"Successfully booked seat {seat.Name}!";
                return RedirectToAction("Details", new { id = eventId });
            }
        }
    }
}