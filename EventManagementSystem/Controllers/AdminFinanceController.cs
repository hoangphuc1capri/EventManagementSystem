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
                AvailableYears = availableYears
            };

            foreach (var evt in events)
            {
                // INFLOW
                decimal ticketRev = evt.Registrations
                    .Where(r => r.Status == "Confirmed" || r.Status == "CheckedIn")
                    .Sum(r => r.TicketType != null ? r.TicketType.Price : evt.TicketPrice);

                decimal sponsorRev = evt.Sponsors.Sum(s => s.Amount);
                decimal grant = evt.GrantAmount;
                decimal totalIn = ticketRev + sponsorRev + grant;

                // OUTFLOW DETAIL (Khai báo biến cục bộ trong vòng lặp)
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
                    ExpGeneral = other
                });
            }

            model.TotalSystemInflow = model.TotalGrants + model.TotalSponsorships + model.TotalTicketSales;
            if (model.TotalMarketingSpend > 0)
                model.MarketingROI = ((model.TotalSystemInflow - model.TotalMarketingSpend) / model.TotalMarketingSpend) * 100;

            // CHART DATA
            var sixMonthsAgo = DateTime.Now.AddMonths(-5);
            for (int i = 0; i < 6; i++)
            {
                var month = sixMonthsAgo.AddMonths(i);
                model.ChartLabels.Add(month.ToString("MMM yyyy"));

                var eventsInMonth = events.Where(e => e.StartDate.Month == month.Month && e.StartDate.Year == month.Year).ToList();
                decimal mRev = 0, mExp = 0;

                foreach (var e in eventsInMonth)
                {
                    decimal t = e.Registrations
                        .Where(r => r.Status == "Confirmed" || r.Status == "CheckedIn")
                        .Sum(r => r.TicketType != null ? r.TicketType.Price : e.TicketPrice);
                    decimal s = e.Sponsors.Sum(x => x.Amount);

                    mRev += (t + s + e.GrantAmount);
                    mExp += e.Budgets.Sum(b => b.ActualCost) +
                            e.ExpenseSpeakers.Sum(x => x.Total) +
                            e.ExpenseAwards.Sum(x => x.Total) +
                            e.ExpenseLogistics.Sum(x => x.Cost) +
                            e.ExpenseSetups.Sum(x => x.Cost);
                }
                model.MonthlyRevenue.Add(mRev);
                model.MonthlyExpenses.Add(mExp);

                decimal mProfit = mRev - mExp;
                model.MonthlyProfit.Add(mProfit);

                // Best Month Logic (Simple)
                if (mProfit > model.BestMonthProfit)
                {
                    model.BestMonth = $"{month:MMM} ({mProfit:N0})";
                    model.BestMonthProfit = mProfit;
                }
            }

            return model;
        }
    }
}