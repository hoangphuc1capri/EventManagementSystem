using ClosedXML.Excel;
using EventManagementSystem.Data;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminFinanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminFinanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. DASHBOARD (XEM TRÊN WEB)
        // ==========================================
        public async Task<IActionResult> Index()
        {
            var model = await CalculateFinancialData();
            return View(model);
        }

        // ==========================================
        // 2. PRINT REPORT (XEM GIAO DIỆN IN)
        // ==========================================
        public async Task<IActionResult> Print()
        {
            var model = await CalculateFinancialData();
            return View(model);
        }

        // ==========================================
        // 3. EXPORT EXCEL (TẢI FILE .XLSX)
        // ==========================================
        public async Task<IActionResult> Export()
        {
            var model = await CalculateFinancialData();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Financial Report");
                var currentRow = 1;

                // --- HEADER ---
                worksheet.Cell(currentRow, 1).Value = "EVENSYS - FINANCIAL REPORT";
                worksheet.Range("A1:F1").Merge().Style.Font.FontSize = 16;
                worksheet.Range("A1:F1").Style.Font.Bold = true;
                worksheet.Range("A1:F1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                currentRow++;
                worksheet.Cell(currentRow, 1).Value = $"Date: {DateTime.Now:dd/MM/yyyy HH:mm}";
                currentRow += 2;

                // --- SUMMARY ---
                worksheet.Cell(currentRow, 1).Value = "TOTAL REVENUE";
                worksheet.Cell(currentRow, 2).Value = model.TotalSystemInflow;
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;

                currentRow++;
                worksheet.Cell(currentRow, 1).Value = "TOTAL EXPENSES";
                worksheet.Cell(currentRow, 2).Value = model.TotalSystemOutflow;
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;

                currentRow++;
                worksheet.Cell(currentRow, 1).Value = "NET PROFIT";
                worksheet.Cell(currentRow, 2).Value = model.TotalBalance;
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;

                // Style Number Format
                worksheet.Range($"B{currentRow - 2}:B{currentRow}").Style.NumberFormat.Format = "#,##0";

                currentRow += 2;

                // --- TABLE HEADER ---
                worksheet.Cell(currentRow, 1).Value = "Event Name";
                worksheet.Cell(currentRow, 2).Value = "Status";
                worksheet.Cell(currentRow, 3).Value = "Revenue";
                worksheet.Cell(currentRow, 4).Value = "Expenses";
                worksheet.Cell(currentRow, 5).Value = "Profit/Loss";
                worksheet.Cell(currentRow, 6).Value = "ROI (%)";

                var headerRange = worksheet.Range($"A{currentRow}:F{currentRow}");
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#0B2447");
                headerRange.Style.Font.FontColor = XLColor.White;

                // --- DATA ROWS ---
                foreach (var item in model.EventSummaries)
                {
                    currentRow++;
                    worksheet.Cell(currentRow, 1).Value = item.EventName;
                    worksheet.Cell(currentRow, 2).Value = item.Status;
                    worksheet.Cell(currentRow, 3).Value = item.Revenue;
                    worksheet.Cell(currentRow, 4).Value = item.Expenses;
                    worksheet.Cell(currentRow, 5).Value = item.Profit;

                    decimal roi = item.Expenses > 0 ? (item.Profit / item.Expenses) : 0;
                    worksheet.Cell(currentRow, 6).Value = roi; // Sẽ format % sau
                }

                // Format cột số
                var dataRange = worksheet.Range($"C{currentRow - model.EventSummaries.Count + 1}:E{currentRow}");
                dataRange.Style.NumberFormat.Format = "#,##0";

                var roiRange = worksheet.Range($"F{currentRow - model.EventSummaries.Count + 1}:F{currentRow}");
                roiRange.Style.NumberFormat.Format = "0%";

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Financial_HQ_{DateTime.Now:yyyyMMdd}.xlsx");
                }
            }
        }

        // ==========================================
        // HELPER: HÀM TÍNH TOÁN DỮ LIỆU CHUNG
        // ==========================================
        // HELPER: HÀM TÍNH TOÁN DỮ LIỆU TÀI CHÍNH TOÀN HỆ THỐNG
        private async Task<SystemFinanceViewModel> CalculateFinancialData()
        {
            // 1. Lấy dữ liệu từ Database (Nạp tất cả các bảng liên quan)
            var events = await _context.Events
                // Nạp thông tin Vé & Loại vé (QUAN TRỌNG ĐỂ TÍNH TIỀN)
                .Include(e => e.Registrations).ThenInclude(r => r.TicketType)

                // Nạp Nguồn thu
                .Include(e => e.Sponsors)

                // Nạp Chi phí (Chung & Đặc thù)
                .Include(e => e.Budgets)
                .Include(e => e.ExpenseSpeakers)
                .Include(e => e.ExpenseAwards)
                .Include(e => e.ExpenseLogistics)
                .Include(e => e.ExpenseSetups)

                .AsNoTracking() // Tối ưu hiệu suất
                .ToListAsync();

            var model = new SystemFinanceViewModel();

            // 2. Duyệt qua từng sự kiện để tính toán
            foreach (var evt in events)
            {
                // --- A. TÍNH NGUỒN THU (INFLOW) ---

                // Doanh thu vé: Cộng tổng giá tiền của các vé có trạng thái 'Confirmed' hoặc 'CheckedIn'
                // Logic: Nếu vé có TicketType thì lấy giá TicketType, nếu không thì lấy giá Event (Fallback)
                decimal ticketRev = evt.Registrations
                    .Where(r => r.Status == "Confirmed" || r.Status == "CheckedIn")
                    .Sum(r => r.TicketType != null ? r.TicketType.Price : evt.TicketPrice);

                decimal sponsorRev = evt.Sponsors.Sum(s => s.Amount);
                decimal grant = evt.GrantAmount;

                decimal totalIn = ticketRev + sponsorRev + grant;

                // --- B. TÍNH CHI PHÍ (OUTFLOW) ---

                decimal general = evt.Budgets.Sum(b => b.ActualCost);
                decimal speakers = evt.ExpenseSpeakers.Sum(x => x.Total);
                decimal awards = evt.ExpenseAwards.Sum(x => x.Total);
                decimal logistics = evt.ExpenseLogistics.Sum(x => x.Cost);
                decimal setups = evt.ExpenseSetups.Sum(x => x.Cost);

                decimal totalOut = general + speakers + awards + logistics + setups;

                // --- C. CỘNG DỒN VÀO TỔNG HỆ THỐNG ---
                model.TotalGrants += grant;
                model.TotalSponsorships += sponsorRev;
                model.TotalTicketSales += ticketRev;
                model.TotalSystemOutflow += totalOut;

                // Cộng dồn chi tiết chi phí (để vẽ biểu đồ)
                model.CostGeneral += general;
                model.CostSpeakers += speakers;
                model.CostAwards += awards;
                model.CostLogistics += logistics;
                model.CostSetup += setups;

                // Thêm vào danh sách tóm tắt
                model.EventSummaries.Add(new EventFinanceSummary
                {
                    EventId = evt.Id,
                    EventName = evt.Name,
                    Revenue = totalIn,
                    Expenses = totalOut, // Profit sẽ tự tính trong Model (Revenue - Expenses)
                    Status = evt.IsActive ? "Active" : "Closed"
                });
            }

            // Tổng thu toàn hệ thống
            model.TotalSystemInflow = model.TotalTicketSales + model.TotalSponsorships + model.TotalGrants;

            // --- D. DỮ LIỆU BIỂU ĐỒ XU HƯỚNG (6 THÁNG GẦN NHẤT) ---
            var sixMonthsAgo = DateTime.Now.AddMonths(-5);
            for (int i = 0; i < 6; i++)
            {
                var month = sixMonthsAgo.AddMonths(i);
                model.ChartLabels.Add(month.ToString("MMM yyyy"));

                // Lọc sự kiện trong tháng này
                var eventsInMonth = events.Where(e => e.StartDate.Month == month.Month && e.StartDate.Year == month.Year).ToList();

                decimal monthRev = 0;
                decimal monthExp = 0;

                foreach (var e in eventsInMonth)
                {
                    // Tính lại doanh thu vé cho tháng này
                    decimal t = e.Registrations
                        .Where(r => r.Status == "Confirmed" || r.Status == "CheckedIn")
                        .Sum(r => r.TicketType != null ? r.TicketType.Price : e.TicketPrice);

                    decimal s = e.Sponsors.Sum(x => x.Amount);

                    monthRev += (t + s + e.GrantAmount);
                    monthExp += (e.Budgets.Sum(b => b.ActualCost) +
                                 e.ExpenseSpeakers.Sum(x => x.Total) +
                                 e.ExpenseAwards.Sum(x => x.Total) +
                                 e.ExpenseLogistics.Sum(x => x.Cost) +
                                 e.ExpenseSetups.Sum(x => x.Cost));
                }

                model.MonthlyRevenue.Add(monthRev);
                model.MonthlyExpenses.Add(monthExp);
            }

            return model;
        }
    }
}