using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using ClosedXML.Excel;
using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,EventManager")] // Chỉ Admin/Manager được quản lý kho
    public class EquipmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public EquipmentsController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // ==========================================
        // 1. TRANG CHÍNH (INVENTORY DASHBOARD)
        // ==========================================

        // GET: Equipments
        public async Task<IActionResult> Index()
        {
            var equipments = await _context.Equipments
                .Include(e => e.Units) // Bắt buộc Include Units để tính toán số lượng
                .AsNoTracking() // Tối ưu hiệu suất vì chỉ đọc
                .ToListAsync();

            return View(equipments);
        }

        // GET: Equipments/Details/5 (UNIT MANAGEMENT)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var equipment = await _context.Equipments
                .Include(e => e.Units)
                .Include(e => e.MaintenanceLogs)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (equipment == null) return NotFound();

            return View(equipment);
        }

        // ==========================================
        // 2. CRUD LOẠI THIẾT BỊ (EQUIPMENT / ASSET TYPE)
        // ==========================================

        // GET: Equipments/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Equipments/Create (Tự động sinh Units)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Equipment equipment, int initialQuantity, string prefixCode)
        {
            if (string.IsNullOrEmpty(prefixCode)) prefixCode = "ITEM";

            if (ModelState.IsValid)
            {
                _context.Add(equipment);
                await _context.SaveChangesAsync(); // Lưu để có EquipmentId trước

                // Tự động sinh các Unit con
                if (initialQuantity > 0)
                {
                    var units = new List<EquipmentUnit>();
                    for (int i = 1; i <= initialQuantity; i++)
                    {
                        units.Add(new EquipmentUnit
                        {
                            EquipmentId = equipment.Id,
                            UnitCode = $"{prefixCode.ToUpper()}-{i:000}",
                            Status = UnitStatus.Available
                        });
                    }
                    _context.EquipmentUnits.AddRange(units);
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = $"Created '{equipment.Name}' with {initialQuantity} units.";
                return RedirectToAction(nameof(Index));
            }
            return View(equipment);
        }

        // GET: Equipments/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var equipment = await _context.Equipments.FindAsync(id);
            if (equipment == null) return NotFound();
            return View(equipment);
        }

        // POST: Equipments/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,ImageUrl,Brand,SerialNumber,Category,Description")] Equipment equipment)
        {
            if (id != equipment.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Chỉ cập nhật thông tin chung, không cập nhật số lượng
                    var dbEquipment = await _context.Equipments.FindAsync(id);
                    if (dbEquipment == null) return NotFound();

                    dbEquipment.Name = equipment.Name;
                    dbEquipment.ImageUrl = equipment.ImageUrl;
                    dbEquipment.Brand = equipment.Brand;
                    dbEquipment.SerialNumber = equipment.SerialNumber;
                    dbEquipment.Category = equipment.Category;
                    dbEquipment.Description = equipment.Description;
                    dbEquipment.LastUpdated = DateTime.Now;

                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Asset information updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Equipments.Any(e => e.Id == equipment.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(equipment);
        }

        // POST: Equipments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var equipment = await _context.Equipments.Include(e => e.Units).FirstOrDefaultAsync(e => e.Id == id);
            if (equipment != null)
            {
                // Xóa các Unit con trước
                _context.EquipmentUnits.RemoveRange(equipment.Units);

                // Sau đó xóa thiết bị cha
                _context.Equipments.Remove(equipment);

                await _context.SaveChangesAsync();
                TempData["Success"] = "Asset and all its units have been deleted.";
            }
            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // 3. QUẢN LÝ TỪNG ĐƠN VỊ (UNIT)
        // ==========================================

        // POST: Thêm hàng tồn kho (Add Stock)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStock(int equipmentId, int quantity, string prefix)
        {
            var equipment = await _context.Equipments.Include(e => e.Units).FirstOrDefaultAsync(e => e.Id == equipmentId);
            if (equipment == null) return NotFound();

            if (quantity > 0)
            {
                int currentCount = equipment.Units.Count > 0 ? equipment.Units.Max(u => int.Parse(u.UnitCode.Split('-').Last())) : 0;

                if (string.IsNullOrEmpty(prefix))
                    prefix = equipment.Units.FirstOrDefault()?.UnitCode.Split('-').First() ?? "ITEM";

                var newUnits = new List<EquipmentUnit>();
                for (int i = 1; i <= quantity; i++)
                {
                    newUnits.Add(new EquipmentUnit
                    {
                        EquipmentId = equipmentId,
                        UnitCode = $"{prefix.ToUpper()}-{(currentCount + i):000}",
                        Status = UnitStatus.Available,
                        Note = "Newly stocked"
                    });
                }
                _context.EquipmentUnits.AddRange(newUnits);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Added {quantity} new units to '{equipment.Name}'.";
            }
            return RedirectToAction(nameof(Details), new { id = equipmentId });
        }

        // POST: Cập nhật Serial Number
        [HttpPost]
        public async Task<IActionResult> UpdateUnit(int unitId, string sn, string note)
        {
            var unit = await _context.EquipmentUnits.FindAsync(unitId);
            if (unit != null)
            {
                unit.SerialNumber = sn;
                unit.Note = note;
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", new { id = unit.EquipmentId });
            }
            return NotFound();
        }

        // GET: Đổi trạng thái Unit
        public async Task<IActionResult> SetUnitStatus(int id, UnitStatus status)
        {
            var unit = await _context.EquipmentUnits.FindAsync(id);
            if (unit == null) return NotFound();

            unit.Status = status;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Status of {unit.UnitCode} updated to {status}.";
            return RedirectToAction("Details", new { id = unit.EquipmentId });
        }

        // ==========================================
        // 4. BÁO CÁO & IN ẤN
        // ==========================================

        // GET: In tem nhãn cho 1 Unit
        public async Task<IActionResult> PrintSingleTag(int id)
        {
            var unit = await _context.EquipmentUnits.Include(u => u.Equipment).FirstOrDefaultAsync(u => u.Id == id);
            if (unit == null) return NotFound();
            return View("PrintLabel", unit);
        }

        // GET: Tạo ảnh QR Code (Helper)
        [HttpGet]
        public IActionResult GetEquipmentQr(int id, string type = "Unit")
        {
            string qrContent = Url.Action("Details", "Equipments", new { id = id }, Request.Scheme) ?? "";
            if (type == "Unit")
            {
                qrContent = Url.Action("Details", "Equipments", new { /* Bạn cần cách để focus vào Unit đó */ }, Request.Scheme) ?? "";
            }

            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            {
                QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrContent, QRCodeGenerator.ECCLevel.Q);
                PngByteQRCode qrCode = new PngByteQRCode(qrCodeData);
                byte[] qrCodeImage = qrCode.GetGraphic(20);
                return File(qrCodeImage, "image/png");
            }
        }

        // GET: Xuất Excel kiểm kê
        public async Task<IActionResult> Export()
        {
            var data = await _context.EquipmentUnits
                .Include(u => u.Equipment)
                .OrderBy(u => u.Equipment!.Name).ThenBy(u => u.UnitCode)
                .AsNoTracking()
                .ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("InventoryAudit");
                var currentRow = 1;

                worksheet.Cell(currentRow, 1).Value = "Asset Tag";
                worksheet.Cell(currentRow, 2).Value = "Equipment Name";
                worksheet.Cell(currentRow, 3).Value = "Category";
                worksheet.Cell(currentRow, 4).Value = "Serial Number";
                worksheet.Cell(currentRow, 5).Value = "Status";
                worksheet.Cell(currentRow, 6).Value = "Notes";
                worksheet.Range("A1:F1").Style.Font.Bold = true;

                foreach (var unit in data)
                {
                    currentRow++;
                    worksheet.Cell(currentRow, 1).Value = unit.UnitCode;
                    worksheet.Cell(currentRow, 2).Value = unit.Equipment?.Name;
                    worksheet.Cell(currentRow, 3).Value = unit.Equipment?.Category.ToString();
                    worksheet.Cell(currentRow, 4).Value = unit.SerialNumber;
                    worksheet.Cell(currentRow, 5).Value = unit.Status.ToString();
                    worksheet.Cell(currentRow, 6).Value = unit.Note;
                }

                worksheet.Columns().AdjustToContents();
                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Inventory_Audit.xlsx");
                }
            }
        }
    }
}