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
    }
}