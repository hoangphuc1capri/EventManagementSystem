using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]

    public class EquipmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EquipmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Equipments
        public async Task<IActionResult> Index()
        {
            return View(await _context.Equipments.ToListAsync());
        }

        // GET: Equipments/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var equipment = await _context.Equipments
                .FirstOrDefaultAsync(m => m.Id == id);
            if (equipment == null)
            {
                return NotFound();
            }

            return View(equipment);
        }

        // GET: Equipments/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Equipments/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,ImageUrl,Quantity,Description")] Equipment equipment)
        {
            if (ModelState.IsValid)
            {
                _context.Add(equipment);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(equipment);
        }

        // GET: Equipments/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var equipment = await _context.Equipments.FindAsync(id);
            if (equipment == null)
            {
                return NotFound();
            }
            return View(equipment);
        }

        // POST: Equipments/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,ImageUrl,Quantity,Description")] Equipment equipment)
        {
            if (id != equipment.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(equipment);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EquipmentExists(equipment.Id))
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
            return View(equipment);
        }

        // GET: Equipments/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var equipment = await _context.Equipments
                .FirstOrDefaultAsync(m => m.Id == id);
            if (equipment == null)
            {
                return NotFound();
            }

            return View(equipment);
        }

        // POST: Equipments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var equipment = await _context.Equipments.FindAsync(id);
            if (equipment != null)
            {
                _context.Equipments.Remove(equipment);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool EquipmentExists(int id)
        {
            return _context.Equipments.Any(e => e.Id == id);
        }

        // POST: Báo hỏng thiết bị
        [HttpPost]
        public async Task<IActionResult> ReportBroken(int id, int quantity, string reason)
        {
            var item = await _context.Equipments.FindAsync(id);
            if (item == null) return NotFound();

            // Giảm số lượng khả dụng, tăng số lượng hỏng
            // (Logic thực tế cần check xem có đủ hàng để báo hỏng không)
            item.BrokenQuantity += quantity;

            // Ghi log
            _context.MaintenanceLogs.Add(new MaintenanceLog
            {
                EquipmentId = id,
                Description = $"Broken: {reason} (Qty: {quantity})",
                Status = MaintenanceStatus.Reported,
                ReportedDate = DateTime.Now
            });

            await _context.SaveChangesAsync();
            TempData["Warning"] = "Equipment reported as broken.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Đưa đi bảo trì
        [HttpPost]
        public async Task<IActionResult> SendToMaintenance(int logId)
        {
            var log = await _context.MaintenanceLogs.Include(l => l.Equipment).FirstOrDefaultAsync(l => l.Id == logId);
            if (log == null) return NotFound();

            log.Status = MaintenanceStatus.InRepair;

            // Chuyển từ Kho Hỏng -> Kho Bảo Trì
            // (Giả định log này ứng với 1 số lượng cụ thể, ở đây làm đơn giản là xử lý theo log)
            if (log.Equipment != null)
            {
                // Logic dịch chuyển số lượng tùy nhu cầu
                log.Equipment.BrokenQuantity--;
                log.Equipment.MaintenanceQuantity++;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = log.EquipmentId });
        }

        // POST: Sửa xong (Nhập lại kho)
        [HttpPost]
        public async Task<IActionResult> Restock(int logId, decimal cost)
        {
            var log = await _context.MaintenanceLogs.Include(l => l.Equipment).FirstOrDefaultAsync(l => l.Id == logId);
            if (log == null) return NotFound();

            log.Status = MaintenanceStatus.Fixed;
            log.ResolvedDate = DateTime.Now;
            log.Cost = cost;

            if (log.Equipment != null)
            {
                log.Equipment.MaintenanceQuantity--; // Giảm kho bảo trì, tự động tăng Available
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Equipment repaired and restocked.";
            return RedirectToAction(nameof(Details), new { id = log.EquipmentId });
        }
    }
}
