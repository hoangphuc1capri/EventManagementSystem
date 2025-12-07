using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "EventManager,Admin")]
    public class VehiclesController : Controller
    {
        private readonly ApplicationDbContext _context;
        public VehiclesController(ApplicationDbContext context) { _context = context; }

        // POST: Thêm xe mới
        [HttpPost]
        public async Task<IActionResult> Create(Vehicle vehicle)
        {
            if (ModelState.IsValid)
            {
                _context.Vehicles.Add(vehicle);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Details", "Events", new { id = vehicle.EventId });
        }

        // POST: Xếp người vào xe
        [HttpPost]
        public async Task<IActionResult> AssignPassenger(int registrationId, int? vehicleId)
        {
            var reg = await _context.Registrations.FindAsync(registrationId);
            if (reg == null) return NotFound();

            // Kiểm tra sức chứa xe (Nếu gán xe)
            if (vehicleId.HasValue)
            {
                var vehicle = await _context.Vehicles.Include(v => v.Passengers).FirstOrDefaultAsync(v => v.Id == vehicleId);
                if (vehicle != null && vehicle.Passengers.Count >= vehicle.Capacity)
                {
                    TempData["Error"] = $"Xe {vehicle.Name} đã đầy!";
                    return RedirectToAction("Details", "Events", new { id = reg.EventId });
                }
            }

            reg.VehicleId = vehicleId; // Gán hoặc Hủy gán (nếu null)
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã cập nhật danh sách xe.";
            return RedirectToAction("Details", "Events", new { id = reg.EventId });
        }
        // POST: Tự động xếp người vào xe
        [HttpPost]
        [Authorize(Roles = "EventManager,Admin")]
        public async Task<IActionResult> AutoAssign(int eventId)
        {
            // 1. Lấy danh sách người tham gia ĐÃ DUYỆT nhưng CHƯA CÓ XE
            var unassignedUsers = await _context.Registrations
                .Where(r => r.EventId == eventId &&
                            r.VehicleId == null &&
                            (r.Status == "Confirmed" || r.Status == "CheckedIn"))
                .ToListAsync();

            if (!unassignedUsers.Any())
            {
                TempData["Error"] = "Tất cả người tham gia đã được xếp xe.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            // 2. Lấy danh sách xe và số chỗ còn trống
            var vehicles = await _context.Vehicles
                .Include(v => v.Passengers)
                .Where(v => v.EventId == eventId)
                .OrderBy(v => v.Name) // Xếp theo tên (Xe 1 -> Xe 2...)
                .ToListAsync();

            int usersAssigned = 0;

            // 3. Thuật toán xếp chỗ (Greedy: Lấp đầy từng xe)
            foreach (var bus in vehicles)
            {
                // Tính số ghế trống
                int emptySeats = bus.Capacity - bus.Passengers.Count;

                if (emptySeats > 0)
                {
                    // Lấy số người tương ứng để nhét vào xe này
                    var usersToBoard = unassignedUsers.Take(emptySeats).ToList();

                    foreach (var user in usersToBoard)
                    {
                        user.VehicleId = bus.Id;
                        usersAssigned++;
                    }

                    // Xóa những người vừa xếp khỏi danh sách chờ để vòng lặp sau không lấy lại
                    unassignedUsers.RemoveRange(0, usersToBoard.Count);

                    if (!unassignedUsers.Any()) break; // Hết người thì dừng
                }
            }

            await _context.SaveChangesAsync();

            if (unassignedUsers.Any())
                TempData["Warning"] = $"Đã xếp {usersAssigned} người. Vẫn còn {unassignedUsers.Count} người chưa có chỗ (hết xe).";
            else
                TempData["Success"] = $"Đã xếp tự động thành công cho {usersAssigned} người!";

            return RedirectToAction("Details", "Events", new { id = eventId });
        }

        // POST: Reset (Xóa tất cả người khỏi xe để xếp lại)
        [HttpPost]
        [Authorize(Roles = "EventManager,Admin")]
        public async Task<IActionResult> ResetAll(int eventId)
        {
            var passengers = await _context.Registrations
                .Where(r => r.EventId == eventId && r.VehicleId != null)
                .ToListAsync();

            foreach (var p in passengers)
            {
                p.VehicleId = null;
            }
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã hủy xếp xe cho tất cả hành khách.";
            return RedirectToAction("Details", "Events", new { id = eventId });
        }
    }

}