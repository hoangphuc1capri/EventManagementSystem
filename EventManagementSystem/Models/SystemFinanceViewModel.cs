namespace EventManagementSystem.Models
{
    public class SystemFinanceViewModel
    {
        // 1. BỘ LỌC
        public int SelectedYear { get; set; }
        public List<int> AvailableYears { get; set; } = new List<int>();

        // 2. TỔNG QUAN (BIG NUMBERS)
        public decimal TotalSystemInflow { get; set; }
        public decimal TotalSystemOutflow { get; set; }
        public decimal TotalBalance => TotalSystemInflow - TotalSystemOutflow; // Tự động tính

        // Chi tiết nguồn thu
        public decimal TotalTicketSales { get; set; }
        public decimal TotalSponsorships { get; set; }
        public decimal TotalGrants { get; set; }

        // Chi tiết chỉ số Marketing (Trả lời câu hỏi giảng viên)
        public decimal TotalMarketingSpend { get; set; }
        public decimal MarketingROI { get; set; }

        // Phân tích thời gian (Best Month/Quarter)
        public string BestMonth { get; set; } = "N/A";
        public decimal BestMonthProfit { get; set; }
        public string BestQuarter { get; set; } = "N/A";

        // 3. DỮ LIỆU BIỂU ĐỒ (CHARTS)
        public List<string> ChartLabels { get; set; } = new List<string>(); // Label tháng
        public List<decimal> MonthlyRevenue { get; set; } = new List<decimal>();
        public List<decimal> MonthlyExpenses { get; set; } = new List<decimal>();
        public List<decimal> MonthlyProfit { get; set; } = new List<decimal>();

        // 4. DỮ LIỆU CƠ CẤU CHI PHÍ (COST BREAKDOWN)
        public decimal CostMarketing { get; set; }
        public decimal CostFandB { get; set; }      // <--- Thêm mới
        public decimal CostVenue { get; set; }      // <--- Thêm mới
        public decimal CostHR { get; set; }         // <--- Thêm mới (Thay cho CostSpeakers cũ nếu muốn gộp)
        public decimal CostProduction { get; set; } // <--- Thêm mới
        public decimal CostLogistics { get; set; }
        public decimal CostAwards { get; set; }
        public decimal CostSetup { get; set; }      // Có thể gộp vào Production
        public decimal CostGeneral { get; set; }

        // 5. DANH SÁCH CHI TIẾT SỰ KIỆN
        public List<EventFinanceSummary> EventSummaries { get; set; } = new List<EventFinanceSummary>();
    }

    public class EventFinanceSummary
    {
        public int EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        // Tổng quan sự kiện
        public decimal Revenue { get; set; }
        public decimal Expenses { get; set; }
        public decimal Profit => Revenue - Expenses;

        // Chi tiết Thu
        public decimal RevTickets { get; set; }
        public decimal RevSponsors { get; set; }
        public decimal RevGrants { get; set; }

        // Chi tiết Chi (Breakdown)
        public decimal ExpMarketing { get; set; }
        public decimal ExpFandB { get; set; }
        public decimal ExpVenue { get; set; }
        public decimal ExpHR { get; set; }
        public decimal ExpProduction { get; set; }
        public decimal ExpLogistics { get; set; }
        public decimal ExpAwards { get; set; }
        public decimal ExpOther { get; set; }
        public decimal ExpSetup { get; set; }
        public decimal ExpGeneral { get; set; }
        public int TotalTicketsSold { get; set; }     // Tổng vé đã bán (tất cả các hạng)
        public int BreakEvenTickets { get; set; }     // Số vé cần bán để hòa vốn
        public decimal AverageTicketPrice { get; set; } // Giá vé trung bình
        public decimal ExpensesToCover { get; set; }   // Số tiền cần bù từ vé (sau khi trừ sponsor/grant)
        
        public int TicketsGap => Math.Max(0, BreakEvenTickets - TotalTicketsSold); // Số vé còn thiếu để hòa vốn
        public decimal RevenueGap => Math.Max(0, ExpensesToCover - RevTickets); // Số tiền còn thiếu từ vé

        // Phần trăm tiến độ hòa vốn
        public decimal BreakEvenProgress => BreakEvenTickets > 0
            ? (decimal)TotalTicketsSold / BreakEvenTickets * 100
            : 0;

        public bool IsProfitable => Revenue > Expenses;
        public bool IsBreakEvenAchieved => TotalTicketsSold >= BreakEvenTickets && BreakEvenTickets > 0;
    }
}