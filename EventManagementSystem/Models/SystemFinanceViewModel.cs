namespace EventManagementSystem.Models
{
    public class SystemFinanceViewModel
    {
        // 1. Tổng quan (Cũ)
        public decimal TotalSystemInflow { get; set; }
        public decimal TotalSystemOutflow { get; set; }
        public decimal TotalBalance => TotalSystemInflow - TotalSystemOutflow;
        public decimal TotalTicketSales { get; set; }
        public decimal TotalSponsorships { get; set; }
        public decimal TotalGrants { get; set; }

        // 2. Dữ liệu Biểu đồ Xu hướng (MỚI)
        public List<string> ChartLabels { get; set; } = new List<string>(); // Tháng 1, Tháng 2...
        public List<decimal> MonthlyRevenue { get; set; } = new List<decimal>();
        public List<decimal> MonthlyExpenses { get; set; } = new List<decimal>();

        // 3. Dữ liệu Biểu đồ Cơ cấu Chi phí (MỚI)
        public decimal CostLogistics { get; set; }
        public decimal CostSpeakers { get; set; }
        public decimal CostAwards { get; set; }
        public decimal CostSetup { get; set; }
        public decimal CostGeneral { get; set; } // Từ bảng Budget cũ

        // 4. Danh sách chi tiết (Cũ)
        public List<EventFinanceSummary> EventSummaries { get; set; } = new List<EventFinanceSummary>();
    }

        public class EventFinanceSummary
    {
        public int EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public decimal Revenue { get; set; } // Thu
        public decimal Expenses { get; set; } // Chi
        public decimal Profit => Revenue - Expenses;
        public string Status { get; set; } = string.Empty;
    }
}