using ClosedXML.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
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
        // Sửa lỗi CS0103: Phải có tham số int? year
        public async Task<IActionResult> Index(int? year)
        {
            // Sửa lỗi CS0128: Chỉ khai báo model 1 lần duy nhất ở đây
            var model = await CalculateFinancialData(year);
            return View(model);
        }

        // ==========================================
        // 2. PRINT REPORT (XEM GIAO DIỆN IN)
        // ==========================================
        // Sửa lỗi CS0103: Thêm tham số int? year
        public async Task<IActionResult> Print(int? year)
        {
            var model = await CalculateFinancialData(year);
            return View(model);
        }

        // ==========================================
        // 3. EXPORT EXCEL (TẢI FILE .XLSX)
        // ==========================================
        // Sửa lỗi CS0103: Thêm tham số int? year
        public async Task<IActionResult> Export(int? year)
        {
            var model = await CalculateFinancialData(year);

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
                worksheet.Cell(currentRow, 1).Value = $"Fiscal Year: {model.SelectedYear}";
                currentRow++;
                worksheet.Cell(currentRow, 1).Value = $"Generated: {DateTime.Now:dd/MM/yyyy HH:mm}";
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

                worksheet.Range($"B{currentRow - 2}:B{currentRow}").Style.NumberFormat.Format = "#,##0";

                currentRow += 2;

                // --- TABLE HEADER ---
                worksheet.Cell(currentRow, 1).Value = "Event Name";
                worksheet.Cell(currentRow, 2).Value = "Status";
                worksheet.Cell(currentRow, 3).Value = "Revenue";
                worksheet.Cell(currentRow, 4).Value = "Expenses";
                worksheet.Cell(currentRow, 5).Value = "Profit/Loss";
                worksheet.Cell(currentRow, 6).Value = "ROI";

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
                    worksheet.Cell(currentRow, 6).Value = roi;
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
                    return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Financial_Report_{model.SelectedYear}.xlsx");
                }
            }
        }

        // ==========================================
        // HELPER: HÀM TÍNH TOÁN DỮ LIỆU
        // ==========================================
        private async Task<SystemFinanceViewModel> CalculateFinancialData(int? year)
        {
            // 1. LẤY DANH SÁCH NĂM
            var availableYears = await _context.Events
                .Select(e => e.StartDate.Year)
                .Distinct()
                .OrderByDescending(y => y)
                .ToListAsync();

            int selectedYear = year ?? (availableYears.Any() ? availableYears.First() : DateTime.Now.Year);

            // 2. QUERY DỮ LIỆU CỦA NĂM ĐƯỢC CHỌN
            var events = await _context.Events
                .Where(e => e.StartDate.Year == selectedYear)
                .Include(e => e.Registrations).ThenInclude(r => r.TicketType)
                .Include(e => e.TicketTypes)
                .Include(e => e.Sponsors)
                .Include(e => e.Budgets)
                .Include(e => e.ExpenseSpeakers)
                .Include(e => e.ExpenseAwards)
                .Include(e => e.ExpenseLogistics)
                .Include(e => e.ExpenseSetups)
                .AsSplitQuery()
                .AsNoTracking()
                .ToListAsync();

            var model = new SystemFinanceViewModel
            {
                SelectedYear = selectedYear,
                AvailableYears = availableYears,
                BestMonth = "N/A", // Mặc định
                BestQuarter = "N/A" // Mặc định
            };

            // Dictionary để tính Quý (Q1, Q2, Q3, Q4)
            var quarterProfits = new Dictionary<string, decimal> { { "Q1", 0 }, { "Q2", 0 }, { "Q3", 0 }, { "Q4", 0 } };

            foreach (var evt in events)
            {
                // INFLOW
                decimal ticketRev = evt.Registrations
                    .Where(r => r.Status == "Confirmed" || r.Status == "CheckedIn")
                    .Sum(r => r.TicketType != null ? r.TicketType.Price : evt.TicketPrice);

                decimal sponsorRev = evt.Sponsors.Sum(s => s.Amount);
                decimal grant = evt.GrantAmount;
                decimal totalIn = ticketRev + sponsorRev + grant;

                // OUTFLOW
                decimal marketing = evt.Budgets.Where(b => b.Category == "Marketing").Sum(b => b.ActualCost);
                decimal fandb = evt.Budgets.Where(b => b.Category == "F&B").Sum(b => b.ActualCost);
                decimal venue = evt.Budgets.Where(b => b.Category == "Venue").Sum(b => b.ActualCost);
                decimal staffBudget = evt.Budgets.Where(b => b.Category == "Staff").Sum(b => b.ActualCost);
                decimal speakers = evt.ExpenseSpeakers.Sum(x => x.Total);
                decimal hrTotal = staffBudget + speakers;

                decimal equipBudget = evt.Budgets.Where(b => b.Category == "Equipment").Sum(b => b.ActualCost);
                decimal setups = evt.ExpenseSetups.Sum(x => x.Cost);
                decimal productionTotal = equipBudget + setups;

                decimal logisticBudget = evt.Budgets.Where(b => b.Category == "Logistics").Sum(b => b.ActualCost);
                decimal logisticSpecific = evt.ExpenseLogistics.Sum(x => x.Cost);
                decimal logisticsTotal = logisticBudget + logisticSpecific;

                decimal awards = evt.ExpenseAwards.Sum(x => x.Total);
                decimal other = evt.Budgets.Where(b => b.Category == "Other").Sum(b => b.ActualCost);

                decimal totalOut = marketing + fandb + venue + hrTotal + productionTotal + logisticsTotal + awards + other;
                decimal profit = totalIn - totalOut;

                // CỘNG DỒN VÀO TỔNG
                model.TotalGrants += grant;
                model.TotalSponsorships += sponsorRev;
                model.TotalTicketSales += ticketRev;
                model.TotalSystemOutflow += totalOut;
                model.TotalMarketingSpend += marketing;

                model.CostMarketing += marketing;
                model.CostFandB += fandb;
                model.CostVenue += venue;
                model.CostHR += hrTotal;
                model.CostProduction += productionTotal;
                model.CostLogistics += logisticsTotal;
                model.CostAwards += awards;
                model.CostGeneral += other;

                // Cộng vào Quý tương ứng của sự kiện
                int q = (evt.StartDate.Month - 1) / 3 + 1;
                quarterProfits[$"Q{q}"] += profit;

                // TÍNH TOÁN BREAK-EVEN PROGRESS
                // 1. Đếm số vé đã bán (chỉ tính Confirmed và CheckedIn)
                int totalTicketsSold = evt.Registrations
                    .Count(r => r.Status == "Confirmed" || r.Status == "CheckedIn");

                // 2. Tính số vé cần bán để hòa vốn
                // Break-even = (Chi phí - Doanh thu từ sponsor và grant) / Giá vé trung bình
                int breakEvenTickets = 0;
                
                // Tính giá vé trung bình (ưu tiên giá thực tế, sau đó giá định nghĩa)
                decimal averageTicketPrice = 0;
                if (totalTicketsSold > 0 && ticketRev > 0)
                {
                    // Nếu đã có vé bán, dùng giá trung bình thực tế
                    averageTicketPrice = ticketRev / totalTicketsSold;
                }
                else if (evt.TicketTypes != null && evt.TicketTypes.Any())
                {
                    // Nếu chưa có vé bán, dùng giá trung bình của các loại vé
                    averageTicketPrice = evt.TicketTypes.Average(tt => tt.Price);
                }
                else if (evt.TicketPrice > 0)
                {
                    // Dùng giá vé mặc định của event
                    averageTicketPrice = evt.TicketPrice;
                }

                // Tính chi phí cần bù từ vé (sau khi trừ sponsor và grant)
                decimal expensesToCover = totalOut - sponsorRev - grant;
                
                // Tính break-even nếu có giá vé và có chi phí cần bù từ vé
                if (averageTicketPrice > 0 && totalOut > 0)
                {
                    if (expensesToCover > 0)
                    {
                        // Có chi phí cần bù từ vé - tính break-even
                        breakEvenTickets = (int)Math.Ceiling(expensesToCover / averageTicketPrice);
                    }
                    // Nếu expensesToCover <= 0: chi phí đã được cover bởi sponsor/grant
                    // Không cần vé để hòa vốn, breakEvenTickets = 0 sẽ hiển thị N/A (hợp lý)
                }
                // Nếu averageTicketPrice = 0: không có giá vé để tính
                // breakEvenTickets = 0 sẽ hiển thị N/A

                model.EventSummaries.Add(new EventFinanceSummary
                {
                    EventId = evt.Id,
                    EventName = evt.Name,
                    Status = evt.IsActive ? "Active" : "Closed",
                    Revenue = totalIn,
                    Expenses = totalOut,
                    RevTickets = ticketRev,
                    RevSponsors = sponsorRev,
                    RevGrants = grant,
                    ExpMarketing = marketing,
                    ExpFandB = fandb,
                    ExpVenue = venue,
                    ExpHR = hrTotal,
                    ExpProduction = productionTotal,
                    ExpLogistics = logisticsTotal,
                    ExpAwards = awards,
                    ExpOther = other,
                    ExpSetup = setups,
                    ExpGeneral = other,
                    TotalTicketsSold = totalTicketsSold,
                    BreakEvenTickets = breakEvenTickets,
                    AverageTicketPrice = averageTicketPrice,
                    ExpensesToCover = expensesToCover
                });
            }

            model.TotalSystemInflow = model.TotalGrants + model.TotalSponsorships + model.TotalTicketSales;
            if (model.TotalMarketingSpend > 0)
                model.MarketingROI = ((model.TotalSystemInflow - model.TotalMarketingSpend) / model.TotalMarketingSpend) * 100;

            // --- TÍNH TOÁN BIỂU ĐỒ (Dữ liệu từng tháng) ---
            // Tạo danh sách 12 tháng của năm được chọn
            for (int m = 1; m <= 12; m++)
            {
                var monthDate = new DateTime(selectedYear, m, 1);
                model.ChartLabels.Add(monthDate.ToString("MMM"));

                // Lọc các sự kiện trong tháng m
                var monthEvents = model.EventSummaries.Where(e => {
                    // Cần truy vấn lại ngày sự kiện từ DB hoặc lưu ngày vào EventSummary
                    // Để đơn giản, ta truy vấn từ list 'events' gốc
                    var originalEvent = events.FirstOrDefault(x => x.Id == e.EventId);
                    return originalEvent != null && originalEvent.StartDate.Month == m;
                }).ToList();

                decimal mRev = monthEvents.Sum(x => x.Revenue);
                decimal mExp = monthEvents.Sum(x => x.Expenses);
                decimal mProfit = mRev - mExp;

                model.MonthlyRevenue.Add(mRev);
                model.MonthlyExpenses.Add(mExp);
                model.MonthlyProfit.Add(mProfit);

                // Tìm Best Month
                if (mProfit > model.BestMonthProfit)
                {
                    model.BestMonth = $"{monthDate:MMM} ({mProfit:N0})";
                    model.BestMonthProfit = mProfit;
                }
            }

            // --- SỬA LỖI Ở ĐÂY: TÍNH BEST QUARTER AN TOÀN ---
            var bestQ = quarterProfits.OrderByDescending(x => x.Value).FirstOrDefault();
            if (bestQ.Key != null)
            {
                model.BestQuarter = $"{bestQ.Key} ({bestQ.Value:N0})";
            }

            return model;
        }
    }
}